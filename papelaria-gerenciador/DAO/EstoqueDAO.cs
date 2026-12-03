using System.Data;
using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;

namespace papelaria_gerenciador.DAO
{
    /// <summary>Movimentação de estoque (entradas e saídas) e histórico.</summary>
    public class EstoqueDAO
    {
        public static readonly string[] MotivosEntrada = { "COMPRA", "AJUSTE", "DEVOLUCAO" };
        public static readonly string[] MotivosSaida = { "AJUSTE", "PERDA" };

        /// <summary>
        /// Registra uma entrada ou saída manual em transação: atualiza o saldo e grava o histórico.
        /// Saídas maiores que o saldo são recusadas.
        /// </summary>
        public void Registrar(int idProduto, string tipo, int quantidade, string motivo, string? observacao)
        {
            if (quantidade <= 0)
                throw new InvalidOperationException("A quantidade deve ser maior que zero.");

            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            try
            {
                AlterarSaldo(conexao, transacao, idProduto, tipo == "ENTRADA" ? quantidade : -quantidade);
                var id = InserirMovimentacao(conexao, transacao, idProduto, tipo, quantidade, motivo, null, null, observacao);
                AuditoriaDAO.Registrar(conexao, transacao, "movimentacoes_estoque", "INSERT", id,
                    $"{tipo} de {quantidade} un. do produto {idProduto} ({motivo})");
                transacao.Commit();
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        /// <summary>Soma (ou subtrai) do saldo, travando a linha. Recusa saldo negativo.</summary>
        internal static void AlterarSaldo(MySqlConnection conexao, MySqlTransaction transacao, int idProduto, int delta)
        {
            int atual;
            using (var cmd = new MySqlCommand("SELECT quantidade FROM estoque WHERE id_produto = @id FOR UPDATE", conexao, transacao))
            {
                cmd.Parameters.AddWithValue("@id", idProduto);
                var valor = cmd.ExecuteScalar();
                if (valor == null)
                {
                    // produto sem registro de estoque: cria com saldo zero
                    using var ins = new MySqlCommand("INSERT INTO estoque (id_produto, quantidade) VALUES (@id, 0)", conexao, transacao);
                    ins.Parameters.AddWithValue("@id", idProduto);
                    ins.ExecuteNonQuery();
                    atual = 0;
                }
                else atual = Convert.ToInt32(valor);
            }

            if (atual + delta < 0)
                throw new InvalidOperationException($"Estoque insuficiente: saldo atual {atual}, saída de {-delta}.");

            using var upd = new MySqlCommand("UPDATE estoque SET quantidade = quantidade + @delta WHERE id_produto = @id", conexao, transacao);
            upd.Parameters.AddWithValue("@delta", delta);
            upd.Parameters.AddWithValue("@id", idProduto);
            upd.ExecuteNonQuery();
        }

        internal static long InserirMovimentacao(MySqlConnection conexao, MySqlTransaction transacao, int idProduto,
            string tipo, int quantidade, string motivo, int? idVenda, int? idPedido, string? observacao)
        {
            using var cmd = new MySqlCommand("""
                INSERT INTO movimentacoes_estoque
                  (id_produto, id_usuario, tipo, quantidade, motivo, id_venda, id_pedido_compra, observacao)
                VALUES (@produto, @usuario, @tipo, @qtd, @motivo, @venda, @pedido, @obs)
                """, conexao, transacao);
            cmd.Parameters.AddWithValue("@produto", idProduto);
            cmd.Parameters.AddWithValue("@usuario", Sessao.UsuarioLogado!.IdUsuario);
            cmd.Parameters.AddWithValue("@tipo", tipo);
            cmd.Parameters.AddWithValue("@qtd", quantidade);
            cmd.Parameters.AddWithValue("@motivo", motivo);
            cmd.Parameters.AddWithValue("@venda", idVenda);
            cmd.Parameters.AddWithValue("@pedido", idPedido);
            cmd.Parameters.AddWithValue("@obs", observacao);
            cmd.ExecuteNonQuery();
            return cmd.LastInsertedId;
        }

        /// <summary>Histórico de movimentações no período (opcionalmente de um produto/tipo).</summary>
        public DataTable Historico(DateTime inicio, DateTime fim, int? idProduto, string? tipo)
        {
            const string sql = """
                SELECT m.data_hora AS `Data`, p.nome AS `Produto`, m.tipo AS `Tipo`, m.quantidade AS `Qtd.`,
                       m.motivo AS `Motivo`, u.nome AS `Usuário`,
                       CASE WHEN m.id_venda IS NOT NULL THEN CONCAT('Venda nº ', m.id_venda)
                            WHEN m.id_pedido_compra IS NOT NULL THEN CONCAT('Pedido nº ', m.id_pedido_compra)
                            ELSE '' END AS `Origem`,
                       m.observacao AS `Observação`
                FROM movimentacoes_estoque m
                JOIN produtos p ON p.id_produto = m.id_produto
                JOIN usuarios u ON u.id_usuario = m.id_usuario
                WHERE m.data_hora >= @inicio AND m.data_hora < @fim
                  AND (@produto IS NULL OR m.id_produto = @produto)
                  AND (@tipo IS NULL OR m.tipo = @tipo)
                ORDER BY m.data_hora DESC, m.id_movimentacao DESC
                """;
            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@inicio", inicio.Date);
            cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1));
            cmd.Parameters.AddWithValue("@produto", idProduto);
            cmd.Parameters.AddWithValue("@tipo", tipo);
            using var adaptador = new MySqlDataAdapter(cmd);
            var tabela = new DataTable();
            adaptador.Fill(tabela);
            return tabela;
        }
    }
}
