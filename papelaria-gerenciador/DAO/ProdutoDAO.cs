using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.DAO
{
    /// <summary>Acesso a dados das tabelas produtos e estoque (1:1).</summary>
    public class ProdutoDAO
    {
        /// <summary>Pesquisa produtos por nome, código de barras ou descrição, com filtro por categoria.</summary>
        public List<Produto> Listar(string filtro = "", int? idCategoria = null,
                                    bool incluirInativos = false, bool somenteEstoqueBaixo = false)
        {
            const string sql = """
                SELECT p.id_produto, p.id_categoria, c.nome AS categoria, p.codigo_barras, p.nome,
                       p.descricao, p.unidade, p.preco_custo, p.preco_venda, p.ativo,
                       COALESCE(e.quantidade, 0)     AS quantidade,
                       COALESCE(e.estoque_minimo, 0) AS estoque_minimo,
                       e.localizacao,
                       COALESCE((SELECT MAX(pr.percentual_desconto)
                                 FROM promocoes_produtos pp
                                 JOIN promocoes pr ON pr.id_promocao = pp.id_promocao
                                 WHERE pp.id_produto = p.id_produto AND pr.ativa = TRUE
                                   AND CURDATE() BETWEEN pr.data_inicio AND pr.data_fim), 0) AS promocao
                FROM produtos p
                JOIN categorias c   ON c.id_categoria = p.id_categoria
                LEFT JOIN estoque e ON e.id_produto   = p.id_produto
                WHERE (@filtro = '' OR p.nome LIKE @like OR p.codigo_barras LIKE @like OR p.descricao LIKE @like)
                  AND (@categoria IS NULL OR p.id_categoria = @categoria)
                  AND (p.ativo = TRUE OR @inativos = TRUE)
                  AND (@baixo = FALSE OR COALESCE(e.quantidade, 0) <= COALESCE(e.estoque_minimo, 0))
                ORDER BY p.nome
                """;

            var f = filtro.Trim();
            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand(sql, conexao);
            cmd.Parameters.AddWithValue("@filtro", f);
            cmd.Parameters.AddWithValue("@like", $"%{f}%");
            cmd.Parameters.AddWithValue("@categoria", idCategoria);
            cmd.Parameters.AddWithValue("@inativos", incluirInativos);
            cmd.Parameters.AddWithValue("@baixo", somenteEstoqueBaixo);

            var lista = new List<Produto>();
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                lista.Add(new Produto
                {
                    IdProduto = r.GetInt32("id_produto"),
                    IdCategoria = r.GetInt32("id_categoria"),
                    CategoriaNome = r.GetString("categoria"),
                    CodigoBarras = r.TextoOuNulo("codigo_barras"),
                    Nome = r.GetString("nome"),
                    Descricao = r.TextoOuNulo("descricao"),
                    Unidade = r.GetString("unidade"),
                    PrecoCusto = r.GetDecimal("preco_custo"),
                    PrecoVenda = r.GetDecimal("preco_venda"),
                    Ativo = r.GetBoolean("ativo"),
                    Quantidade = r.GetInt32("quantidade"),
                    EstoqueMinimo = r.GetInt32("estoque_minimo"),
                    Localizacao = r.TextoOuNulo("localizacao"),
                    PromocaoPercentual = r.GetDecimal("promocao"),
                });
            }
            return lista;
        }

        /// <summary>
        /// Cadastra o produto e cria o registro de estoque em uma única transação.
        /// Se houver estoque inicial, registra também a movimentação de ENTRADA.
        /// </summary>
        public int Inserir(Produto p, int estoqueInicial)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            try
            {
                using (var cmd = new MySqlCommand("""
                    INSERT INTO produtos (id_categoria, codigo_barras, nome, descricao, unidade, preco_custo, preco_venda)
                    VALUES (@categoria, @codigo, @nome, @descricao, @unidade, @custo, @venda)
                    """, conexao, transacao))
                {
                    ParametrosProduto(cmd, p);
                    cmd.ExecuteNonQuery();
                    p.IdProduto = (int)cmd.LastInsertedId;
                }

                using (var cmd = new MySqlCommand("""
                    INSERT INTO estoque (id_produto, quantidade, estoque_minimo, localizacao)
                    VALUES (@produto, @quantidade, @minimo, @local)
                    """, conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@produto", p.IdProduto);
                    cmd.Parameters.AddWithValue("@quantidade", estoqueInicial);
                    cmd.Parameters.AddWithValue("@minimo", p.EstoqueMinimo);
                    cmd.Parameters.AddWithValue("@local", p.Localizacao);
                    cmd.ExecuteNonQuery();
                }

                if (estoqueInicial > 0)
                {
                    using var cmd = new MySqlCommand("""
                        INSERT INTO movimentacoes_estoque (id_produto, id_usuario, tipo, quantidade, motivo, observacao)
                        VALUES (@produto, @usuario, 'ENTRADA', @quantidade, 'AJUSTE', 'Estoque inicial do cadastro')
                        """, conexao, transacao);
                    cmd.Parameters.AddWithValue("@produto", p.IdProduto);
                    cmd.Parameters.AddWithValue("@usuario", Sessao.UsuarioLogado!.IdUsuario);
                    cmd.Parameters.AddWithValue("@quantidade", estoqueInicial);
                    cmd.ExecuteNonQuery();
                }

                AuditoriaDAO.Registrar(conexao, transacao, "produtos", "INSERT", p.IdProduto,
                    $"Produto cadastrado: {p.Nome} (estoque inicial {estoqueInicial})");
                transacao.Commit();
                return p.IdProduto;
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        /// <summary>Atualiza o cadastro e os parâmetros de estoque (mínimo e localização).
        /// A quantidade só muda por movimentação de estoque ou venda.</summary>
        public void Atualizar(Produto p)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            try
            {
                using (var cmd = new MySqlCommand("""
                    UPDATE produtos
                    SET id_categoria = @categoria, codigo_barras = @codigo, nome = @nome, descricao = @descricao,
                        unidade = @unidade, preco_custo = @custo, preco_venda = @venda
                    WHERE id_produto = @id
                    """, conexao, transacao))
                {
                    ParametrosProduto(cmd, p);
                    cmd.Parameters.AddWithValue("@id", p.IdProduto);
                    cmd.ExecuteNonQuery();
                }

                // INSERT ... ON DUPLICATE KEY: garante o registro de estoque mesmo para produtos antigos sem ele
                using (var cmd = new MySqlCommand("""
                    INSERT INTO estoque (id_produto, quantidade, estoque_minimo, localizacao)
                    VALUES (@produto, 0, @minimo, @local)
                    ON DUPLICATE KEY UPDATE estoque_minimo = @minimo, localizacao = @local
                    """, conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@produto", p.IdProduto);
                    cmd.Parameters.AddWithValue("@minimo", p.EstoqueMinimo);
                    cmd.Parameters.AddWithValue("@local", p.Localizacao);
                    cmd.ExecuteNonQuery();
                }

                AuditoriaDAO.Registrar(conexao, transacao, "produtos", "UPDATE", p.IdProduto, $"Produto alterado: {p.Nome}");
                transacao.Commit();
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        /// <summary>Ativa ou inativa o produto (exclusão lógica, preserva histórico de vendas).</summary>
        public void AlterarSituacao(int idProduto, bool ativo, string nome)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();

            using var cmd = new MySqlCommand("UPDATE produtos SET ativo = @ativo WHERE id_produto = @id", conexao, transacao);
            cmd.Parameters.AddWithValue("@ativo", ativo);
            cmd.Parameters.AddWithValue("@id", idProduto);
            cmd.ExecuteNonQuery();

            AuditoriaDAO.Registrar(conexao, transacao, "produtos", "UPDATE", idProduto,
                $"Produto {(ativo ? "reativado" : "inativado")}: {nome}");
            transacao.Commit();
        }

        private static void ParametrosProduto(MySqlCommand cmd, Produto p)
        {
            cmd.Parameters.AddWithValue("@categoria", p.IdCategoria);
            cmd.Parameters.AddWithValue("@codigo", p.CodigoBarras);
            cmd.Parameters.AddWithValue("@nome", p.Nome);
            cmd.Parameters.AddWithValue("@descricao", p.Descricao);
            cmd.Parameters.AddWithValue("@unidade", p.Unidade);
            cmd.Parameters.AddWithValue("@custo", p.PrecoCusto);
            cmd.Parameters.AddWithValue("@venda", p.PrecoVenda);
        }
    }
}
