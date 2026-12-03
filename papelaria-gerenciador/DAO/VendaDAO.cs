using System.Data;
using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.DAO
{
    /// <summary>Registro, consulta, cancelamento e relatórios de vendas.</summary>
    public class VendaDAO
    {
        public static readonly string[] FormasPagamento = { "DINHEIRO", "DEBITO", "CREDITO", "PIX" };

        /// <summary>
        /// Registra a venda em UMA transação: confere e trava o estoque, grava a venda e os itens,
        /// dá baixa no estoque e registra as movimentações de saída. Se algo falhar, nada é gravado.
        /// </summary>
        public int Registrar(int? idCliente, string formaPagamento, IReadOnlyList<ItemVenda> itens)
        {
            if (itens.Count == 0)
                throw new InvalidOperationException("Adicione pelo menos um produto à venda.");

            var usuario = Sessao.UsuarioLogado ?? throw new InvalidOperationException("Nenhum usuário logado.");

            var combos = itens.Where(i => i.EhCombo).ToList();
            var produtos = Expandir(itens);   // combos abertos nos produtos que os formam

            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            try
            {
                // 1) Confere o estoque travando as linhas (FOR UPDATE) para evitar venda simultânea
                foreach (var item in produtos)
                {
                    using var cmd = new MySqlCommand("""
                        SELECT e.quantidade, p.ativo, p.nome
                        FROM produtos p LEFT JOIN estoque e ON e.id_produto = p.id_produto
                        WHERE p.id_produto = @id
                        FOR UPDATE
                        """, conexao, transacao);
                    cmd.Parameters.AddWithValue("@id", item.IdProduto);
                    using var r = cmd.ExecuteReader();
                    if (!r.Read())
                        throw new InvalidOperationException($"Produto {item.Produto} não encontrado.");
                    var disponivel = r.IsDBNull(0) ? 0 : r.GetInt32(0);
                    if (!r.GetBoolean(1))
                        throw new InvalidOperationException($"O produto {r.GetString(2)} está inativo.");
                    if (disponivel < item.Quantidade)
                        throw new InvalidOperationException(
                            $"Estoque insuficiente para {r.GetString(2)}: disponível {disponivel}, solicitado {item.Quantidade}.");
                }

                // 2) Cabeçalho da venda (totais calculados)
                var subtotal = produtos.Sum(i => i.Bruto);
                var desconto = produtos.Sum(i => i.Desconto);
                int idVenda;
                using (var cmd = new MySqlCommand("""
                    INSERT INTO vendas (id_cliente, id_usuario, forma_pagamento, subtotal, desconto, valor_total, status)
                    VALUES (@cliente, @usuario, @forma, @subtotal, @desconto, @total, 'CONCLUIDA')
                    """, conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@cliente", idCliente);
                    cmd.Parameters.AddWithValue("@usuario", usuario.IdUsuario);
                    cmd.Parameters.AddWithValue("@forma", formaPagamento);
                    cmd.Parameters.AddWithValue("@subtotal", subtotal);
                    cmd.Parameters.AddWithValue("@desconto", desconto);
                    cmd.Parameters.AddWithValue("@total", subtotal - desconto);
                    cmd.ExecuteNonQuery();
                    idVenda = (int)cmd.LastInsertedId;
                }

                // 3) Itens, baixa no estoque e movimentação de saída
                foreach (var item in produtos)
                {
                    using (var cmd = new MySqlCommand("""
                        INSERT INTO itens_venda (id_venda, id_produto, quantidade, preco_unitario, desconto)
                        VALUES (@venda, @produto, @qtd, @preco, @desconto)
                        """, conexao, transacao))
                    {
                        cmd.Parameters.AddWithValue("@venda", idVenda);
                        cmd.Parameters.AddWithValue("@produto", item.IdProduto);
                        cmd.Parameters.AddWithValue("@qtd", item.Quantidade);
                        cmd.Parameters.AddWithValue("@preco", item.PrecoUnitario);
                        cmd.Parameters.AddWithValue("@desconto", item.Desconto);
                        cmd.ExecuteNonQuery();
                    }
                    EstoqueDAO.AlterarSaldo(conexao, transacao, item.IdProduto, -item.Quantidade);
                    EstoqueDAO.InserirMovimentacao(conexao, transacao, item.IdProduto, "SAIDA", item.Quantidade,
                        "VENDA", idVenda, null, null);
                }

                // 4) Combos vendidos (N:N vendas_combos)
                foreach (var combo in combos)
                {
                    using var cmd = new MySqlCommand("""
                        INSERT INTO vendas_combos (id_venda, id_combo, quantidade, preco_unitario)
                        VALUES (@venda, @combo, @qtd, @preco)
                        """, conexao, transacao);
                    cmd.Parameters.AddWithValue("@venda", idVenda);
                    cmd.Parameters.AddWithValue("@combo", combo.IdCombo);
                    cmd.Parameters.AddWithValue("@qtd", combo.Quantidade);
                    cmd.Parameters.AddWithValue("@preco", combo.PrecoCombo);
                    cmd.ExecuteNonQuery();
                }

                AuditoriaDAO.Registrar(conexao, transacao, "vendas", "INSERT", idVenda,
                    $"Venda registrada: {itens.Count} item(ns){(combos.Count > 0 ? $" ({combos.Count} combo(s))" : "")}, total R$ {subtotal - desconto:N2}");
                transacao.Commit();
                return idVenda;
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        /// <summary>
        /// Abre cada combo nos produtos que o formam e junta tudo por produto (itens_venda tem um registro por produto).
        /// O desconto do combo é repartido entre os produtos na proporção do preço de cada um.
        /// </summary>
        private static List<ItemVenda> Expandir(IReadOnlyList<ItemVenda> itens)
        {
            var porProduto = new Dictionary<int, (ItemVenda item, decimal descontoExtra)>();
            void Somar(int idProduto, string nome, int qtd, decimal preco, decimal desconto, decimal percentual)
            {
                if (porProduto.TryGetValue(idProduto, out var atual))
                {
                    atual.item.Quantidade += qtd;
                    porProduto[idProduto] = (atual.item, atual.descontoExtra + desconto);
                }
                else
                    porProduto[idProduto] = (new ItemVenda
                    {
                        IdProduto = idProduto, Produto = nome, Quantidade = qtd,
                        PrecoUnitario = preco, PercentualDesconto = percentual,
                    }, desconto);
            }

            foreach (var item in itens)
            {
                if (!item.EhCombo)
                {
                    Somar(item.IdProduto, item.Produto, item.Quantidade, item.PrecoUnitario, item.Desconto, 0);
                    continue;
                }
                var restante = item.Desconto;
                for (var i = 0; i < item.Componentes.Count; i++)
                {
                    var c = item.Componentes[i];
                    var qtd = c.Quantidade * item.Quantidade;
                    var parte = i == item.Componentes.Count - 1
                        ? restante
                        : Math.Round(item.Desconto * (qtd * c.PrecoUnitario) / item.Bruto, 2);
                    restante -= parte;
                    Somar(c.IdProduto, c.Produto, qtd, c.PrecoUnitario, parte, 0);
                }
            }

            // o desconto já vem calculado (promoção + combo): guarda como valor fixo no item
            return porProduto.Values.Select(v => new ItemVenda
            {
                IdProduto = v.item.IdProduto,
                Produto = v.item.Produto,
                Quantidade = v.item.Quantidade,
                PrecoUnitario = v.item.PrecoUnitario,
                DescontoFixo = v.descontoExtra,
            }).ToList();
        }

        /// <summary>Cancela a venda e devolve os produtos ao estoque (transação).</summary>
        public void Cancelar(int idVenda, string motivo)
        {
            using var conexao = Conexao.Abrir();
            using var transacao = conexao.BeginTransaction();
            try
            {
                using (var cmd = new MySqlCommand("SELECT status FROM vendas WHERE id_venda = @id FOR UPDATE", conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", idVenda);
                    var status = cmd.ExecuteScalar() as string
                        ?? throw new InvalidOperationException("Venda não encontrada.");
                    if (status != "CONCLUIDA")
                        throw new InvalidOperationException("Esta venda já está cancelada.");
                }

                using (var cmd = new MySqlCommand("UPDATE vendas SET status = 'CANCELADA' WHERE id_venda = @id", conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", idVenda);
                    cmd.ExecuteNonQuery();
                }

                var itens = new List<(int produto, int qtd)>();
                using (var cmd = new MySqlCommand("SELECT id_produto, quantidade FROM itens_venda WHERE id_venda = @id", conexao, transacao))
                {
                    cmd.Parameters.AddWithValue("@id", idVenda);
                    using var r = cmd.ExecuteReader();
                    while (r.Read()) itens.Add((r.GetInt32(0), r.GetInt32(1)));
                }

                foreach (var (produto, qtd) in itens)
                {
                    EstoqueDAO.AlterarSaldo(conexao, transacao, produto, qtd);
                    EstoqueDAO.InserirMovimentacao(conexao, transacao, produto, "ENTRADA", qtd, "DEVOLUCAO",
                        idVenda, null, "Cancelamento da venda nº " + idVenda);
                }

                AuditoriaDAO.Registrar(conexao, transacao, "vendas", "UPDATE", idVenda, $"Venda cancelada. Motivo: {motivo}");
                transacao.Commit();
            }
            catch
            {
                transacao.Rollback();
                throw;
            }
        }

        /// <summary>Histórico de vendas no período, com filtro por situação e texto (nº, cliente ou vendedor).</summary>
        public DataTable Historico(DateTime inicio, DateTime fim, string? status, string filtro)
        {
            const string sql = """
                SELECT id_venda AS `Nº`, data_hora AS `Data`, cliente AS `Cliente`, vendedor AS `Vendedor`,
                       forma_pagamento AS `Pagamento`, qtd_itens AS `Itens`, subtotal AS `Subtotal`,
                       desconto AS `Desconto`, valor_total AS `Total`, status AS `Situação`
                FROM vw_historico_vendas
                WHERE data_hora >= @inicio AND data_hora < @fim
                  AND (@status IS NULL OR status = @status)
                  AND (@filtro = '' OR cliente LIKE @like OR vendedor LIKE @like OR CAST(id_venda AS CHAR) = @filtro)
                ORDER BY data_hora DESC, id_venda DESC
                """;
            return Consultar(sql, cmd =>
            {
                cmd.Parameters.AddWithValue("@inicio", inicio.Date);
                cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1));
                cmd.Parameters.AddWithValue("@status", status);
                cmd.Parameters.AddWithValue("@filtro", filtro.Trim());
                cmd.Parameters.AddWithValue("@like", $"%{filtro.Trim()}%");
            });
        }

        public DataTable Itens(int idVenda) => Consultar("""
            SELECT p.nome AS `Produto`, iv.quantidade AS `Qtd.`, iv.preco_unitario AS `Preço`,
                   iv.desconto AS `Desconto`, iv.subtotal AS `Subtotal`
            FROM itens_venda iv JOIN produtos p ON p.id_produto = iv.id_produto
            WHERE iv.id_venda = @id
            ORDER BY p.nome
            """, cmd => cmd.Parameters.AddWithValue("@id", idVenda));

        // ------------------------------------------------------------------ relatório
        public (int vendas, decimal faturamento, decimal descontos, decimal ticketMedio, int canceladas) Resumo(DateTime inicio, DateTime fim)
        {
            var t = Consultar("""
                SELECT SUM(status = 'CONCLUIDA')                                      AS vendas,
                       COALESCE(SUM(CASE WHEN status = 'CONCLUIDA' THEN valor_total END), 0) AS faturamento,
                       COALESCE(SUM(CASE WHEN status = 'CONCLUIDA' THEN desconto END), 0)    AS descontos,
                       COALESCE(AVG(CASE WHEN status = 'CONCLUIDA' THEN valor_total END), 0) AS ticket,
                       SUM(status = 'CANCELADA')                                      AS canceladas
                FROM vendas WHERE data_hora >= @inicio AND data_hora < @fim
                """, cmd => Periodo(cmd, inicio, fim));
            var l = t.Rows[0];
            int Int(object o) => o is DBNull ? 0 : Convert.ToInt32(o);
            return (Int(l["vendas"]), Convert.ToDecimal(l["faturamento"]), Convert.ToDecimal(l["descontos"]),
                    Math.Round(Convert.ToDecimal(l["ticket"]), 2), Int(l["canceladas"]));
        }

        public DataTable PorProduto(DateTime inicio, DateTime fim) => Consultar("""
            SELECT p.nome AS `Produto`, c.nome AS `Categoria`, SUM(iv.quantidade) AS `Qtd. vendida`,
                   SUM(iv.subtotal) AS `Faturamento`
            FROM itens_venda iv
            JOIN vendas v     ON v.id_venda = iv.id_venda AND v.status = 'CONCLUIDA'
            JOIN produtos p   ON p.id_produto = iv.id_produto
            JOIN categorias c ON c.id_categoria = p.id_categoria
            WHERE v.data_hora >= @inicio AND v.data_hora < @fim
            GROUP BY p.id_produto, p.nome, c.nome
            ORDER BY `Faturamento` DESC
            """, cmd => Periodo(cmd, inicio, fim));

        public DataTable PorVendedor(DateTime inicio, DateTime fim) => Consultar("""
            SELECT u.nome AS `Vendedor`, COUNT(*) AS `Vendas`, SUM(v.valor_total) AS `Faturamento`,
                   ROUND(AVG(v.valor_total), 2) AS `Ticket médio`
            FROM vendas v JOIN usuarios u ON u.id_usuario = v.id_usuario
            WHERE v.status = 'CONCLUIDA' AND v.data_hora >= @inicio AND v.data_hora < @fim
            GROUP BY u.id_usuario, u.nome
            ORDER BY `Faturamento` DESC
            """, cmd => Periodo(cmd, inicio, fim));

        public DataTable PorPagamento(DateTime inicio, DateTime fim) => Consultar("""
            SELECT forma_pagamento AS `Forma de pagamento`, COUNT(*) AS `Vendas`, SUM(valor_total) AS `Faturamento`
            FROM vendas
            WHERE status = 'CONCLUIDA' AND data_hora >= @inicio AND data_hora < @fim
            GROUP BY forma_pagamento
            ORDER BY `Faturamento` DESC
            """, cmd => Periodo(cmd, inicio, fim));

        public DataTable PorDia(DateTime inicio, DateTime fim) => Consultar("""
            SELECT DATE(data_hora) AS `Dia`, COUNT(*) AS `Vendas`, SUM(valor_total) AS `Faturamento`
            FROM vendas
            WHERE status = 'CONCLUIDA' AND data_hora >= @inicio AND data_hora < @fim
            GROUP BY DATE(data_hora)
            ORDER BY `Dia`
            """, cmd => Periodo(cmd, inicio, fim));

        private static void Periodo(MySqlCommand cmd, DateTime inicio, DateTime fim)
        {
            cmd.Parameters.AddWithValue("@inicio", inicio.Date);
            cmd.Parameters.AddWithValue("@fim", fim.Date.AddDays(1));
        }

        private static DataTable Consultar(string sql, Action<MySqlCommand> parametros)
        {
            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand(sql, conexao);
            parametros(cmd);
            using var adaptador = new MySqlDataAdapter(cmd);
            var tabela = new DataTable();
            adaptador.Fill(tabela);
            return tabela;
        }
    }
}
