using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.DAO
{
    /// <summary>Acesso a dados da tabela clientes.</summary>
    public class ClienteDAO
    {
        private const string Campos = """
            id_cliente, nome, cpf, email, telefone, endereco, cidade, uf, data_cadastro, ativo
            """;

        /// <summary>Pesquisa clientes por nome, CPF, e-mail, telefone ou cidade.</summary>
        public List<Cliente> Listar(string filtro = "", bool incluirInativos = false)
        {
            var sql = $"""
                SELECT {Campos}
                FROM clientes
                WHERE (@filtro = '' OR nome LIKE @like OR email LIKE @like OR telefone LIKE @like
                       OR cidade LIKE @like OR (@digitos <> '' AND cpf LIKE @likeDigitos))
                  AND (ativo = TRUE OR @inativos = TRUE)
                ORDER BY nome
                """;

            var f = filtro.Trim();
            var digitos = Validacao.ApenasDigitos(f);

            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@filtro", f);
            cmd.Parameters.AddWithValue("@like", $"%{f}%");
            cmd.Parameters.AddWithValue("@digitos", digitos);
            cmd.Parameters.AddWithValue("@likeDigitos", $"%{digitos}%");
            cmd.Parameters.AddWithValue("@inativos", incluirInativos);

            var lista = new List<Cliente>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(Ler(r));
            return lista;
        }

        public int Inserir(Cliente c)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();

            using var cmd = new MySqlCommand("""
                INSERT INTO clientes (nome, cpf, email, telefone, endereco, cidade, uf)
                VALUES (@nome, @cpf, @email, @telefone, @endereco, @cidade, @uf)
                """, conexao, transacao);
            Parametros(cmd, c);
            cmd.ExecuteNonQuery();
            c.IdCliente = (int)cmd.LastInsertedId;

            AuditoriaDAO.Registrar(conexao, transacao, "clientes", "INSERT", c.IdCliente, $"Cliente cadastrado: {c.Nome}");
            transacao.Commit();
            return c.IdCliente;
        }

        public void Atualizar(Cliente c)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();

            using var cmd = new MySqlCommand("""
                UPDATE clientes
                SET nome = @nome, cpf = @cpf, email = @email, telefone = @telefone,
                    endereco = @endereco, cidade = @cidade, uf = @uf
                WHERE id_cliente = @id
                """, conexao, transacao);
            Parametros(cmd, c);
            cmd.Parameters.AddWithValue("@id", c.IdCliente);
            cmd.ExecuteNonQuery();

            AuditoriaDAO.Registrar(conexao, transacao, "clientes", "UPDATE", c.IdCliente, $"Cliente alterado: {c.Nome}");
            transacao.Commit();
        }

        /// <summary>Ativa ou inativa o cliente (exclusão lógica, preserva o histórico de vendas).</summary>
        public void AlterarSituacao(int idCliente, bool ativo, string nome)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();

            using var cmd = new MySqlCommand("UPDATE clientes SET ativo = @ativo WHERE id_cliente = @id", conexao, transacao);
            cmd.Parameters.AddWithValue("@ativo", ativo);
            cmd.Parameters.AddWithValue("@id", idCliente);
            cmd.ExecuteNonQuery();

            AuditoriaDAO.Registrar(conexao, transacao, "clientes", "UPDATE", idCliente,
                $"Cliente {(ativo ? "reativado" : "inativado")}: {nome}");
            transacao.Commit();
        }

        private static void Parametros(MySqlCommand cmd, Cliente c)
        {
            cmd.Parameters.AddWithValue("@nome", c.Nome);
            cmd.Parameters.AddWithValue("@cpf", c.Cpf);
            cmd.Parameters.AddWithValue("@email", c.Email);
            cmd.Parameters.AddWithValue("@telefone", c.Telefone);
            cmd.Parameters.AddWithValue("@endereco", c.Endereco);
            cmd.Parameters.AddWithValue("@cidade", c.Cidade);
            cmd.Parameters.AddWithValue("@uf", c.Uf);
        }

        private static Cliente Ler(MySqlDataReader r) => new()
        {
            IdCliente = r.GetInt32("id_cliente"),
            Nome = r.GetString("nome"),
            Cpf = r.TextoOuNulo("cpf"),
            Email = r.TextoOuNulo("email"),
            Telefone = r.TextoOuNulo("telefone"),
            Endereco = r.TextoOuNulo("endereco"),
            Cidade = r.TextoOuNulo("cidade"),
            Uf = r.TextoOuNulo("uf"),
            DataCadastro = r.GetDateTime("data_cadastro"),
            Ativo = r.GetBoolean("ativo"),
        };
    }
}
