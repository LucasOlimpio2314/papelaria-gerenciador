using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.DAO
{
    /// <summary>Acesso a dados de combos e kits (tabelas combos e combos_produtos).</summary>
    public class ComboDAO
    {
        /// <summary>Lista os combos (com os produtos de cada um), filtrando por nome ou descrição.</summary>
        public List<Combo> Listar(string filtro = "", bool incluirInativos = false)
        {
            using var conexao = Conexao.Abrir();
            var combos = new List<Combo>();
            using (var cmd = new MySqlCommand("""
                SELECT id_combo, nome, descricao, preco, ativo
                FROM combos
                WHERE (@inativos OR ativo = TRUE)
                  AND (@filtro = '' OR nome LIKE @like OR descricao LIKE @like)
                ORDER BY nome
                """, conexao))
            {
                cmd.Parameters.AddWithValue("@inativos", incluirInativos);
                cmd.Parameters.AddWithValue("@filtro", filtro.Trim());
                cmd.Parameters.AddWithValue("@like", $"%{filtro.Trim()}%");
                using var r = cmd.ExecuteReader();
                while (r.Read())
                    combos.Add(new Combo
                    {
                        IdCombo = r.GetInt32("id_combo"),
                        Nome = r.GetString("nome"),
                        Descricao = r.TextoOuNulo("descricao"),
                        Preco = r.GetDecimal("preco"),
                        Ativo = r.GetBoolean("ativo"),
                    });
            }
            if (combos.Count == 0) return combos;

            // produtos de todos os combos listados em uma consulta só
            var porId = combos.ToDictionary(c => c.IdCombo);
            using (var cmd = new MySqlCommand("""
                SELECT cp.id_combo, cp.id_produto, p.nome, cp.quantidade, p.preco_venda,
                       COALESCE(e.quantidade, 0) AS em_estoque, p.ativo
                FROM combos_produtos cp
                JOIN produtos p     ON p.id_produto = cp.id_produto
                LEFT JOIN estoque e ON e.id_produto = cp.id_produto
                ORDER BY p.nome
                """, conexao))
            {
                using var r = cmd.ExecuteReader();
                while (r.Read())
                    if (porId.TryGetValue(r.GetInt32(0), out var combo))
                        combo.Itens.Add(new ItemCombo
                        {
                            IdProduto = r.GetInt32(1),
                            Produto = r.GetString(2),
                            Quantidade = r.GetInt32(3),
                            PrecoUnitario = r.GetDecimal(4),
                            EmEstoque = r.GetInt32(5),
                            ProdutoAtivo = r.GetBoolean(6),
                        });
            }
            return combos;
        }

        /// <summary>Insere ou atualiza o combo e regrava a lista de produtos dele, tudo em uma transação.</summary>
        public int Salvar(Combo c)
        {
            if (c.Itens.Count == 0)
                throw new InvalidOperationException("Adicione pelo menos um produto ao combo.");

            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            try
            {
                var novo = c.IdCombo == 0;
                using (var cmd = new MySqlCommand(novo
                    ? "INSERT INTO combos (nome, descricao, preco) VALUES (@nome, @descricao, @preco)"
                    : "UPDATE combos SET nome = @nome, descricao = @descricao, preco = @preco WHERE id_combo = @id",
                    conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@nome", c.Nome);
                    cmd.Parameters.AddWithValue("@descricao", c.Descricao);
                    cmd.Parameters.AddWithValue("@preco", c.Preco);
                    cmd.Parameters.AddWithValue("@id", c.IdCombo);
                    cmd.ExecuteNonQuery();
                    if (novo) c.IdCombo = (int)cmd.LastInsertedId;
                }

                using (var cmd = new MySqlCommand("DELETE FROM combos_produtos WHERE id_combo = @id", conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", c.IdCombo);
                    cmd.ExecuteNonQuery();
                }
                foreach (var item in c.Itens)
                {
                    using var cmd = new MySqlCommand(
                        "INSERT INTO combos_produtos (id_combo, id_produto, quantidade) VALUES (@combo, @produto, @qtd)",
                        conexao, transacao);
                    cmd.Parameters.AddWithValue("@combo", c.IdCombo);
                    cmd.Parameters.AddWithValue("@produto", item.IdProduto);
                    cmd.Parameters.AddWithValue("@qtd", item.Quantidade);
                    cmd.ExecuteNonQuery();
                }

                AuditoriaDAO.Registrar(conexao, transacao, "combos", novo ? "INSERT" : "UPDATE", c.IdCombo,
                    $"Combo {(novo ? "cadastrado" : "alterado")}: {c.Nome} ({c.QtdProdutos} produtos, R$ {c.Preco:N2})");
                transacao.Commit();
                return c.IdCombo;
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        public void AlterarSituacao(int id, bool ativo, string nome)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            using var cmd = new MySqlCommand("UPDATE combos SET ativo = @ativo WHERE id_combo = @id", conexao, transacao);
            cmd.Parameters.AddWithValue("@ativo", ativo);
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            AuditoriaDAO.Registrar(conexao, transacao, "combos", "UPDATE", id, $"Combo {(ativo ? "reativado" : "inativado")}: {nome}");
            transacao.Commit();
        }
    }
}
