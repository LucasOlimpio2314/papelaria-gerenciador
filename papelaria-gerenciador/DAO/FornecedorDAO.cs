using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.DAO
{
    /// <summary>Acesso a dados de fornecedores e do relacionamento N:N fornecedores_produtos.</summary>
    public class FornecedorDAO
    {
        public List<Fornecedor> Listar(string filtro = "", bool incluirInativos = false)
        {
            const string sql = """
                SELECT f.*, (SELECT COUNT(*) FROM fornecedores_produtos fp WHERE fp.id_fornecedor = f.id_fornecedor) AS qtd_produtos
                FROM fornecedores f
                WHERE (@filtro = '' OR f.razao_social LIKE @like OR f.nome_fantasia LIKE @like
                       OR f.cidade LIKE @like OR (@digitos <> '' AND f.cnpj LIKE @likeDigitos))
                  AND (f.ativo = TRUE OR @inativos = TRUE)
                ORDER BY f.razao_social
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

            var lista = new List<Fornecedor>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                lista.Add(new Fornecedor
                {
                    IdFornecedor = r.GetInt32("id_fornecedor"),
                    RazaoSocial = r.GetString("razao_social"),
                    NomeFantasia = r.TextoOuNulo("nome_fantasia"),
                    Cnpj = r.GetString("cnpj"),
                    Email = r.TextoOuNulo("email"),
                    Telefone = r.TextoOuNulo("telefone"),
                    Endereco = r.TextoOuNulo("endereco"),
                    Cidade = r.TextoOuNulo("cidade"),
                    Uf = r.TextoOuNulo("uf"),
                    Ativo = r.GetBoolean("ativo"),
                    QtdProdutos = r.GetInt32("qtd_produtos"),
                });
            }
            return lista;
        }

        public int Salvar(Fornecedor f)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            var novo = f.IdFornecedor == 0;
            var sql = novo
                ? """
                  INSERT INTO fornecedores (razao_social, nome_fantasia, cnpj, email, telefone, endereco, cidade, uf)
                  VALUES (@razao, @fantasia, @cnpj, @email, @telefone, @endereco, @cidade, @uf)
                  """
                : """
                  UPDATE fornecedores SET razao_social = @razao, nome_fantasia = @fantasia, cnpj = @cnpj, email = @email,
                         telefone = @telefone, endereco = @endereco, cidade = @cidade, uf = @uf
                  WHERE id_fornecedor = @id
                  """;
            using var cmd = new MySqlCommand(sql, conexao, transacao);
            cmd.Parameters.AddWithValue("@razao", f.RazaoSocial);
            cmd.Parameters.AddWithValue("@fantasia", f.NomeFantasia);
            cmd.Parameters.AddWithValue("@cnpj", f.Cnpj);
            cmd.Parameters.AddWithValue("@email", f.Email);
            cmd.Parameters.AddWithValue("@telefone", f.Telefone);
            cmd.Parameters.AddWithValue("@endereco", f.Endereco);
            cmd.Parameters.AddWithValue("@cidade", f.Cidade);
            cmd.Parameters.AddWithValue("@uf", f.Uf);
            cmd.Parameters.AddWithValue("@id", f.IdFornecedor);
            cmd.ExecuteNonQuery();
            if (novo) f.IdFornecedor = (int)cmd.LastInsertedId;

            AuditoriaDAO.Registrar(conexao, transacao, "fornecedores", novo ? "INSERT" : "UPDATE", f.IdFornecedor,
                $"Fornecedor {(novo ? "cadastrado" : "alterado")}: {f.RazaoSocial}");
            transacao.Commit();
            return f.IdFornecedor;
        }

        public void AlterarSituacao(int id, bool ativo, string nome)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            using var cmd = new MySqlCommand("UPDATE fornecedores SET ativo = @ativo WHERE id_fornecedor = @id", conexao, transacao);
            cmd.Parameters.AddWithValue("@ativo", ativo);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar(conexao, transacao, "fornecedores", "UPDATE", id,
                $"Fornecedor {(ativo ? "reativado" : "inativado")}: {nome}");
            transacao.Commit();
        }

        // ------------------------------------------------------------------ N:N com produtos
        public List<ProdutoFornecido> ListarProdutos(int idFornecedor)
        {
            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand("""
                SELECT fp.id_produto, p.nome, fp.preco_compra, fp.prazo_entrega_dias
                FROM fornecedores_produtos fp JOIN produtos p ON p.id_produto = fp.id_produto
                WHERE fp.id_fornecedor = @id ORDER BY p.nome
                """, conexao);
            cmd.Parameters.AddWithValue("@id", idFornecedor);
            var lista = new List<ProdutoFornecido>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
                lista.Add(new ProdutoFornecido
                {
                    IdProduto = r.GetInt32(0), Produto = r.GetString(1),
                    PrecoCompra = r.GetDecimal(2), PrazoEntregaDias = r.GetInt16(3),
                });
            return lista;
        }

        /// <summary>Vincula (ou atualiza o preço/prazo de) um produto ao fornecedor.</summary>
        public void SalvarProduto(int idFornecedor, int idProduto, decimal precoCompra, int prazoDias)
        {
            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand("""
                INSERT INTO fornecedores_produtos (id_fornecedor, id_produto, preco_compra, prazo_entrega_dias)
                VALUES (@f, @p, @preco, @prazo)
                ON DUPLICATE KEY UPDATE preco_compra = @preco, prazo_entrega_dias = @prazo
                """, conexao);
            cmd.Parameters.AddWithValue("@f", idFornecedor);
            cmd.Parameters.AddWithValue("@p", idProduto);
            cmd.Parameters.AddWithValue("@preco", precoCompra);
            cmd.Parameters.AddWithValue("@prazo", prazoDias);
            cmd.ExecuteNonQuery();
        }

        public void RemoverProduto(int idFornecedor, int idProduto)
        {
            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand(
                "DELETE FROM fornecedores_produtos WHERE id_fornecedor = @f AND id_produto = @p", conexao);
            cmd.Parameters.AddWithValue("@f", idFornecedor);
            cmd.Parameters.AddWithValue("@p", idProduto);
            cmd.ExecuteNonQuery();
        }
    }
}
