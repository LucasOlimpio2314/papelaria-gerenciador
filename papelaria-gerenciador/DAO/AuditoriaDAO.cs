using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;

namespace papelaria_gerenciador.DAO
{
    /// <summary>Registra as operações dos usuários na tabela auditoria.</summary>
    public static class AuditoriaDAO
    {
        /// <summary>
        /// Grava um registro de auditoria usando a mesma conexão/transação da operação,
        /// para que a auditoria seja confirmada ou desfeita junto com ela.
        /// </summary>
        public static void Registrar(MySqlConnection conexao, MySqlTransaction? transacao,
                                     string tabela, string operacao, long? idRegistro, string detalhes)
        {
            const string sql = """
                INSERT INTO auditoria (id_usuario, tabela, operacao, id_registro, detalhes)
                VALUES (@usuario, @tabela, @operacao, @id, @detalhes)
                """;
            using var cmd = new MySqlCommand(sql, conexao, transacao);
            cmd.Parameters.AddWithValue("@usuario", Sessao.UsuarioLogado?.IdUsuario);
            cmd.Parameters.AddWithValue("@tabela", tabela);
            cmd.Parameters.AddWithValue("@operacao", operacao);
            cmd.Parameters.AddWithValue("@id", idRegistro);
            cmd.Parameters.AddWithValue("@detalhes", detalhes.Length > 500 ? detalhes[..500] : detalhes);
            cmd.ExecuteNonQuery();
        }
    }
}
