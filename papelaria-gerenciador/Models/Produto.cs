namespace papelaria_gerenciador.Models
{
    /// <summary>Representa um registro da tabela produtos, com os dados de estoque (tabela estoque, 1:1).</summary>
    public class Produto
    {
        public int IdProduto { get; set; }
        public int IdCategoria { get; set; }
        public string? CodigoBarras { get; set; }
        public string Nome { get; set; } = "";
        public string? Descricao { get; set; }
        public string Unidade { get; set; } = "UN";
        public decimal PrecoCusto { get; set; }
        public decimal PrecoVenda { get; set; }
        public bool Ativo { get; set; } = true;

        // ---- dados vindos de outras tabelas (consulta) ----
        public string CategoriaNome { get; set; } = "";
        public int Quantidade { get; set; }
        public int EstoqueMinimo { get; set; } = 5;
        public string? Localizacao { get; set; }
        /// <summary>Maior % de desconto entre as promoções ativas hoje (0 = sem promoção).</summary>
        public decimal PromocaoPercentual { get; set; }

        /// <summary>Valor do estoque a preço de custo.</summary>
        public decimal ValorEstoque => Quantidade * PrecoCusto;

        public bool EstoqueBaixo => Quantidade <= EstoqueMinimo;
        public string Situacao => Ativo ? "Ativo" : "Inativo";
        public string SituacaoEstoque => Quantidade <= 0 ? "Sem estoque" : EstoqueBaixo ? "Repor" : "OK";

        /// <summary>Margem de lucro sobre o custo, em %.</summary>
        public decimal Margem => PrecoCusto > 0 ? Math.Round((PrecoVenda - PrecoCusto) / PrecoCusto * 100, 1) : 0;
    }
}
