using System.Diagnostics;
using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;

namespace papelaria_gerenciador.Versionamento
{
    /// <summary>Número de versão no formato MAIOR.MENOR.CORRECAO, comparado nível a nível.</summary>
    public readonly record struct NumeroVersao(int Maior, int Menor, int Correcao) : IComparable<NumeroVersao>
    {
        public int CompareTo(NumeroVersao outra) =>
            Maior != outra.Maior ? Maior.CompareTo(outra.Maior) :
            Menor != outra.Menor ? Menor.CompareTo(outra.Menor) :
            Correcao.CompareTo(outra.Correcao);

        public static bool operator <(NumeroVersao a, NumeroVersao b) => a.CompareTo(b) < 0;
        public static bool operator >(NumeroVersao a, NumeroVersao b) => a.CompareTo(b) > 0;
        public static bool operator <=(NumeroVersao a, NumeroVersao b) => a.CompareTo(b) <= 0;
        public static bool operator >=(NumeroVersao a, NumeroVersao b) => a.CompareTo(b) >= 0;

        public override string ToString() => $"{Maior}.{Menor}.{Correcao}";
    }

    /// <summary>Uma versão registrada: número, anotação do que faz e o método que a executa.</summary>
    public sealed record ItemVersao(NumeroVersao Numero, string Descricao, Action Executar);

    /// <summary>Erro que impede o sistema de abrir (falha numa versão ou incompatibilidade).</summary>
    public class AtualizacaoException : Exception
    {
        public AtualizacaoException(string mensagem, Exception? interna = null) : base(mensagem, interna) { }
    }

    /// <summary>
    /// Motor do versionamento: compara a versão da classe com a do banco e executa,
    /// em ordem, os métodos de versão que faltam. Não é preciso alterar este arquivo
    /// para criar versões novas — isso é feito em VersaoSistema.cs.
    /// </summary>
    public partial class VersaoSistema
    {
        /// <summary>Versão definida pelas constantes no topo de VersaoSistema.cs.</summary>
        public static NumeroVersao Atual => new(MAIOR, MENOR, CORRECAO);

        private MySqlConnection? _conexao;
        private MySqlTransaction? _transacao;

        private static ItemVersao V(int maior, int menor, int correcao, string descricao, Action metodo) =>
            new(new NumeroVersao(maior, menor, correcao), descricao, metodo);

        /// <summary>
        /// Deixa o banco na mesma versão do sistema. Retorna as versões executadas
        /// (lista vazia quando o banco já estava atualizado).
        /// </summary>
        public List<ItemVersao> Atualizar(IProgress<string>? progresso = null)
        {
            var versoes = Versoes().ToList();
            ValidarLista(versoes);

            progresso?.Report("Conectando ao MySQL...");
            using (var servidor = Conexao.AbrirServidor())
            using (var cmd = new MySqlCommand(
                       $"CREATE DATABASE IF NOT EXISTS `{Conexao.Banco}` " +
                       "DEFAULT CHARACTER SET utf8mb4 DEFAULT COLLATE utf8mb4_0900_ai_ci", servidor))
                cmd.ExecuteNonQuery();

            using var conexao = Conexao.Abrir();
            _conexao = conexao;
            try
            {
                CriarTabelasDeControle();
                var versaoBanco = LerVersaoDoBanco();

                if (versaoBanco > Atual)
                    throw new AtualizacaoException(
                        $"O banco de dados está na versão {versaoBanco}, mais nova que a deste sistema ({Atual}).\n" +
                        "Atualize o sistema antes de utilizá-lo.");

                var pendentes = versoes.Where(v => v.Numero > versaoBanco && v.Numero <= Atual).ToList();
                var executadas = new List<ItemVersao>();

                for (int i = 0; i < pendentes.Count; i++)
                {
                    var item = pendentes[i];
                    progresso?.Report($"Atualizando para a versão {item.Numero}  ({i + 1} de {pendentes.Count})\n{item.Descricao}");
                    var cronometro = Stopwatch.StartNew();

                    // Obs.: no MySQL, comandos de estrutura (CREATE/ALTER) confirmam sozinhos.
                    // Por isso cada versão deve poder rodar de novo sem quebrar (IF NOT EXISTS).
                    _transacao = conexao.BeginTransaction();
                    try
                    {
                        item.Executar();
                        GravarVersao(item, cronometro.ElapsedMilliseconds);
                        _transacao.Commit();
                    }
                    catch (Exception ex)
                    {
                        try { _transacao.Rollback(); } catch { /* conexão já pode estar inválida */ }
                        _transacao = null;
                        RegistrarFalha(item, cronometro.ElapsedMilliseconds, ex);
                        throw new AtualizacaoException(
                            $"Falha ao executar a versão {item.Numero} - {item.Descricao}\n\n{ex.Message}\n\n" +
                            $"O banco continua na versão {versaoBanco}. Corrija o problema e abra o sistema novamente.", ex);
                    }
                    _transacao = null;
                    versaoBanco = item.Numero;
                    executadas.Add(item);
                }
                return executadas;
            }
            finally
            {
                _conexao = null;
                _transacao = null;
            }
        }

        /// <summary>Consulta a versão gravada no banco (0.0.0 se o controle ainda não existir).</summary>
        public static NumeroVersao ConsultarVersaoDoBanco()
        {
            var vs = new VersaoSistema();
            using var conexao = Conexao.Abrir();
            vs._conexao = conexao;
            return vs.TabelaExiste("versao_sistema") ? vs.LerVersaoDoBanco() : default;
        }

        // ------------------------------------------------------------------
        // Controle de versão no banco
        // ------------------------------------------------------------------
        private static void ValidarLista(List<ItemVersao> versoes)
        {
            for (int i = 1; i < versoes.Count; i++)
                if (versoes[i].Numero <= versoes[i - 1].Numero)
                    throw new AtualizacaoException(
                        $"A lista de versões está fora de ordem ou repetida: {versoes[i - 1].Numero} vem antes de {versoes[i].Numero}.");

            if (Atual != default && versoes.All(v => v.Numero != Atual))
                throw new AtualizacaoException(
                    $"As constantes indicam a versão {Atual}, mas não existe método registrado para ela em Versoes().");

            var acima = versoes.FirstOrDefault(v => v.Numero > Atual);
            if (acima != null)
                throw new AtualizacaoException(
                    $"A versão {acima.Numero} está registrada, mas as constantes estão em {Atual}.\n" +
                    "Suba MAIOR / MENOR / CORRECAO para a última versão.");
        }

        private void CriarTabelasDeControle()
        {
            Sql("""
                CREATE TABLE IF NOT EXISTS versao_sistema (
                  id            TINYINT UNSIGNED NOT NULL DEFAULT 1,
                  maior         INT      NOT NULL,
                  menor         INT      NOT NULL,
                  correcao      INT      NOT NULL,
                  atualizado_em DATETIME NOT NULL DEFAULT CURRENT_TIMESTAMP,
                  CONSTRAINT pk_versao_sistema PRIMARY KEY (id),
                  CONSTRAINT ck_versao_sistema_unica CHECK (id = 1)
                ) ENGINE=InnoDB COMMENT='Versão atual do banco (uma única linha)'
                """);
            Sql("INSERT IGNORE INTO versao_sistema (id, maior, menor, correcao) VALUES (1, 0, 0, 0)");
            Sql("""
                CREATE TABLE IF NOT EXISTS versao_sistema_historico (
                  id_historico BIGINT UNSIGNED AUTO_INCREMENT,
                  versao       VARCHAR(20)  NOT NULL,
                  descricao    VARCHAR(255) NOT NULL,
                  sucesso      BOOLEAN      NOT NULL,
                  erro         TEXT         NULL,
                  tempo_ms     INT          NOT NULL,
                  executado_em DATETIME     NOT NULL DEFAULT CURRENT_TIMESTAMP,
                  CONSTRAINT pk_versao_historico PRIMARY KEY (id_historico)
                ) ENGINE=InnoDB COMMENT='Log de cada versão executada'
                """);
        }

        private NumeroVersao LerVersaoDoBanco()
        {
            using var cmd = Comando("SELECT maior, menor, correcao FROM versao_sistema WHERE id = 1");
            using var r = cmd.ExecuteReader();
            return r.Read() ? new NumeroVersao(r.GetInt32(0), r.GetInt32(1), r.GetInt32(2)) : default;
        }

        private void GravarVersao(ItemVersao item, long tempoMs)
        {
            using (var cmd = Comando(
                       "UPDATE versao_sistema SET maior = @maior, menor = @menor, correcao = @correcao, " +
                       "atualizado_em = NOW() WHERE id = 1"))
            {
                cmd.Parameters.AddWithValue("@maior", item.Numero.Maior);
                cmd.Parameters.AddWithValue("@menor", item.Numero.Menor);
                cmd.Parameters.AddWithValue("@correcao", item.Numero.Correcao);
                cmd.ExecuteNonQuery();
            }
            InserirHistorico(item, tempoMs, sucesso: true, erro: null);
        }

        private void RegistrarFalha(ItemVersao item, long tempoMs, Exception ex)
        {
            try { InserirHistorico(item, tempoMs, sucesso: false, erro: ex.Message); }
            catch { /* o registro da falha não pode esconder o erro original */ }
        }

        private void InserirHistorico(ItemVersao item, long tempoMs, bool sucesso, string? erro)
        {
            using var cmd = Comando(
                "INSERT INTO versao_sistema_historico (versao, descricao, sucesso, erro, tempo_ms) " +
                "VALUES (@versao, @descricao, @sucesso, @erro, @tempo)");
            cmd.Parameters.AddWithValue("@versao", item.Numero.ToString());
            cmd.Parameters.AddWithValue("@descricao", item.Descricao);
            cmd.Parameters.AddWithValue("@sucesso", sucesso);
            cmd.Parameters.AddWithValue("@erro", erro);
            cmd.Parameters.AddWithValue("@tempo", (int)tempoMs);
            cmd.ExecuteNonQuery();
        }

        // ------------------------------------------------------------------
        // Ferramentas para os métodos de versão
        // ------------------------------------------------------------------
        private MySqlCommand Comando(string sql) =>
            new(sql, _conexao ?? throw new InvalidOperationException("Sem conexão ativa."), _transacao)
            { CommandTimeout = 300 };

        /// <summary>Executa um ou mais comandos SQL.</summary>
        private void Sql(string sql)
        {
            using var cmd = Comando(sql);
            cmd.ExecuteNonQuery();
        }

        /// <summary>Retorna o primeiro valor de uma consulta.</summary>
        private object? Escalar(string sql)
        {
            using var cmd = Comando(sql);
            var valor = cmd.ExecuteScalar();
            return valor is DBNull ? null : valor;
        }

        /// <summary>True se a consulta retornar pelo menos uma linha.</summary>
        private bool Existe(string sql) => Escalar(sql) != null;

        private bool TabelaExiste(string tabela) =>
            Existe($"SELECT 1 FROM information_schema.tables WHERE table_schema = DATABASE() AND table_name = '{tabela}'");

        private bool ColunaExiste(string tabela, string coluna) =>
            Existe($"SELECT 1 FROM information_schema.columns WHERE table_schema = DATABASE() " +
                   $"AND table_name = '{tabela}' AND column_name = '{coluna}'");

        private bool IndiceExiste(string tabela, string indice) =>
            Existe($"SELECT 1 FROM information_schema.statistics WHERE table_schema = DATABASE() " +
                   $"AND table_name = '{tabela}' AND index_name = '{indice}'");
    }
}
