using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.DAO
{
    /// <summary>Acesso a dados da tabela categorias.</summary>
    public class CategoriaDAO
    {
        /// <summary>Lista as categorias (com a quantidade de produtos), filtrando pelo nome.</summary>
        public List<Categoria> Listar(string filtro = "")
        {
            const string sql = """
                SELECT c.id_categoria, c.nome, c.descricao, COUNT(p.id_produto) AS qtd_produtos
                FROM categorias c
                LEFT JOIN produtos p ON p.id_categoria = c.id_categoria
                WHERE @filtro = '' OR c.nome LIKE @like OR c.descricao LIKE @like
                GROUP BY c.id_categoria, c.nome, c.descricao
                ORDER BY c.nome
                """;

            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@filtro", filtro.Trim());
            cmd.Parameters.AddWithValue("@like", $"%{filtro.Trim()}%");

            var lista = new List<Categoria>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                lista.Add(new Categoria
                {
                    IdCategoria = r.GetInt32("id_categoria"),
                    Nome = r.GetString("nome"),
                    Descricao = r.TextoOuNulo("descricao"),
                    QtdProdutos = r.GetInt32("qtd_produtos"),
                });
            }
            return lista;
        }

        public int Inserir(Categoria c)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();

            using var cmd = new MySqlCommand(
                "INSERT INTO categorias (nome, descricao) VALUES (@nome, @descricao)", conexao, transacao);
            cmd.Parameters.AddWithValue("@nome", c.Nome);
            cmd.Parameters.AddWithValue("@descricao", c.Descricao);
            cmd.ExecuteNonQuery();
            c.IdCategoria = (int)cmd.LastInsertedId;

            AuditoriaDAO.Registrar(conexao, transacao, "categorias", "INSERT", c.IdCategoria, $"Categoria criada: {c.Nome}");
            transacao.Commit();
            return c.IdCategoria;
        }

        public void Atualizar(Categoria c)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();

            using var cmd = new MySqlCommand(
                "UPDATE categorias SET nome = @nome, descricao = @descricao WHERE id_categoria = @id",
                conexao, transacao);
            cmd.Parameters.AddWithValue("@nome", c.Nome);
            cmd.Parameters.AddWithValue("@descricao", c.Descricao);
            cmd.Parameters.AddWithValue("@id", c.IdCategoria);
            cmd.ExecuteNonQuery();

            AuditoriaDAO.Registrar(conexao, transacao, "categorias", "UPDATE", c.IdCategoria, $"Categoria alterada: {c.Nome}");
            transacao.Commit();
        }

        /// <summary>Exclui a categoria. Falha (erro 1451) se houver produtos ligados a ela.</summary>
        public void Excluir(int idCategoria, string nome)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();

            using var cmd = new MySqlCommand("DELETE FROM categorias WHERE id_categoria = @id", conexao, transacao);
            cmd.Parameters.AddWithValue("@id", idCategoria);
            cmd.ExecuteNonQuery();

            AuditoriaDAO.Registrar(conexao, transacao, "categorias", "DELETE", idCategoria, $"Categoria excluída: {nome}");
            transacao.Commit();
        }
    }
}
