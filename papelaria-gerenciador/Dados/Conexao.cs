using MySql.Data.MySqlClient;

namespace papelaria_gerenciador.Dados
{
    /// <summary>
    /// Centraliza a criação de conexões com o MySQL.
    /// Os dados de acesso ficam no arquivo "conexao.ini", ao lado do executável
    /// (esse arquivo não vai para o GitHub; use "conexao.exemplo.ini" como modelo).
    /// </summary>
    public static class Conexao
    {
        private const string ArquivoConfig = "conexao.ini";

        private static readonly Lazy<Dictionary<string, string>> _config = new(LerConfig);

        public static string Servidor => Valor("Servidor", "localhost");
        public static string Porta => Valor("Porta", "3306");
        public static string Banco => Valor("Banco", "papelaria");
        public static string Usuario => Valor("Usuario", "root");
        private static string Senha => Valor("Senha", "");

        /// <summary>Conexão já aberta com o banco do sistema.</summary>
        public static MySqlConnection Abrir() => AbrirInterno(incluirBanco: true);

        /// <summary>Conexão aberta no servidor, sem selecionar banco (usada para criar o banco).</summary>
        public static MySqlConnection AbrirServidor() => AbrirInterno(incluirBanco: false);

        private static MySqlConnection AbrirInterno(bool incluirBanco)
        {
            var csb = new MySqlConnectionStringBuilder
            {
                Server = Servidor,
                Port = uint.Parse(Porta),
                UserID = Usuario,
                Password = Senha,
                CharacterSet = "utf8mb4",
                AllowUserVariables = true,
                SslMode = MySqlSslMode.Disabled,
            };
            if (incluirBanco)
                csb.Database = Banco;

            var conexao = new MySqlConnection(csb.ConnectionString);
            conexao.Open();
            return conexao;
        }

        private static string Valor(string chave, string padrao) =>
            _config.Value.TryGetValue(chave, out var v) && v.Length > 0 ? v : padrao;

        private static Dictionary<string, string> LerConfig()
        {
            var dados = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var caminho = Path.Combine(AppContext.BaseDirectory, ArquivoConfig);
            if (!File.Exists(caminho))
                throw new FileNotFoundException(
                    $"Arquivo de configuração não encontrado: {caminho}\n" +
                    "Copie \"conexao.exemplo.ini\" para \"conexao.ini\" e informe a senha do MySQL.");

            foreach (var linha in File.ReadAllLines(caminho))
            {
                var l = linha.Trim();
                if (l.Length == 0 || l.StartsWith(';') || l.StartsWith('#') || l.StartsWith('['))
                    continue;
                var i = l.IndexOf('=');
                if (i > 0)
                    dados[l[..i].Trim()] = l[(i + 1)..].Trim();
            }
            return dados;
        }
    }
}
