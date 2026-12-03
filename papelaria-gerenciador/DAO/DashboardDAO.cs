using System.Data;
using MySql.Data.MySqlClient;
using papelaria_gerenciador.Dados;

namespace papelaria_gerenciador.DAO
{
    /// <summary>Números exibidos nos cartões do painel inicial.</summary>
    public sealed record IndicadoresDashboard(
        int VendasHojeQtd,
        decimal VendasHojeValor,
        int VendasMesQtd,
        decimal VendasMesValor,
        int ProdutosAtivos,
        int ProdutosEstoqueBaixo,
        int ClientesAtivos);

    /// <summary>Consultas do painel inicial (tela principal).</summary>
    public class DashboardDAO
    {
        public IndicadoresDashboard ObterIndicadores()
        {
            const string sql = """
                SELECT
                  (SELECT COUNT(*) FROM vendas
                    WHERE status = 'CONCLUIDA' AND data_hora >= CURDATE())                          AS hoje_qtd,
                  (SELECT COALESCE(SUM(valor_total), 0) FROM vendas
                    WHERE status = 'CONCLUIDA' AND data_hora >= CURDATE())                          AS hoje_valor,
                  (SELECT COUNT(*) FROM vendas
                    WHERE status = 'CONCLUIDA' AND data_hora >= DATE_FORMAT(CURDATE(), '%Y-%m-01')) AS mes_qtd,
                  (SELECT COALESCE(SUM(valor_total), 0) FROM vendas
                    WHERE status = 'CONCLUIDA' AND data_hora >= DATE_FORMAT(CURDATE(), '%Y-%m-01')) AS mes_valor,
                  (SELECT COUNT(*) FROM produtos WHERE ativo = TRUE)                                AS produtos,
                  (SELECT COUNT(*) FROM vw_estoque_baixo)                                           AS estoque_baixo,
                  (SELECT COUNT(*) FROM clientes WHERE ativo = TRUE)                                AS clientes
                """;

            using var conexao = Conexao.Abrir();
            using var cmd = new MySqlCommand(sql, conexao);
            using var r = cmd.ExecuteReader();
            r.Read();
            return new IndicadoresDashboard(
                Convert.ToInt32(r["hoje_qtd"]),
                Convert.ToDecimal(r["hoje_valor"]),
                Convert.ToInt32(r["mes_qtd"]),
                Convert.ToDecimal(r["mes_valor"]),
                Convert.ToInt32(r["produtos"]),
                Convert.ToInt32(r["estoque_baixo"]),
                Convert.ToInt32(r["clientes"]));
        }

        /// <summary>Produtos com estoque igual ou abaixo do mínimo (os mais críticos primeiro).</summary>
        public DataTable ListarEstoqueBaixo() => Consultar("""
            SELECT produto        AS `Produto`,
                   categoria      AS `Categoria`,
                   quantidade     AS `Qtd.`,
                   estoque_minimo AS `Mínimo`
            FROM vw_estoque_baixo
            ORDER BY quantidade - estoque_minimo, produto
            LIMIT 50
            """);

        /// <summary>Últimas 10 vendas registradas.</summary>
        public DataTable ListarUltimasVendas() => Consultar("""
            SELECT id_venda    AS `Nº`,
                   data_hora   AS `Data`,
                   cliente     AS `Cliente`,
                   vendedor    AS `Vendedor`,
                   valor_total AS `Total`,
                   status      AS `Situação`
            FROM vw_historico_vendas
            ORDER BY data_hora DESC, id_venda DESC
            LIMIT 10
            """);

        private static DataTable Consultar(string sql)
        {
            using var conexao = Conexao.Abrir();
            using var adaptador = new MySqlDataAdapter(sql, conexao);
            var tabela = new DataTable();
            adaptador.Fill(tabela);
            return tabela;
        }
    }
}
