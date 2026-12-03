namespace papelaria_gerenciador.Models
{
    /// <summary>Combo ou kit: um conjunto de produtos vendido por um preço especial (tabela combos).</summary>
    public class Combo
    {
        public int IdCombo { get; set; }
        public string Nome { get; set; } = "";
        public string? Descricao { get; set; }
        /// <summary>Preço do combo inteiro.</summary>
        public decimal Preco { get; set; }
        public bool Ativo { get; set; } = true;

        /// <summary>Produtos que formam o combo (tabela combos_produtos, N:N).</summary>
        public List<ItemCombo> Itens { get; set; } = new();

        /// <summary>Quanto custariam os produtos comprados separados.</summary>
        public decimal PrecoNormal => Itens.Sum(i => i.Subtotal);
        /// <summary>Preço cobrado na venda: nunca mais que os produtos separados (se os preços dos produtos baixarem depois).</summary>
        public decimal PrecoVenda => PrecoNormal > 0 ? Math.Min(Preco, PrecoNormal) : Preco;
        /// <summary>Produtos do combo que foram inativados (o combo não pode ser vendido enquanto houver algum).</summary>
        public List<string> ProdutosInativos => Itens.Where(i => !i.ProdutoAtivo).Select(i => i.Produto).ToList();
        public decimal Economia => Math.Max(0, PrecoNormal - PrecoVenda);
        public decimal EconomiaPercentual => PrecoNormal > 0 ? Math.Round(Economia / PrecoNormal * 100, 1) : 0;
        public int QtdProdutos => Itens.Sum(i => i.Quantidade);
        public string Situacao => Ativo ? "Ativo" : "Inativo";

        /// <summary>Quantos combos dá para montar com o estoque atual (limitado pelo produto que acaba primeiro).</summary>
        public int Disponivel => Itens.Count == 0 || Itens.Any(i => !i.ProdutoAtivo) ? 0 : Itens.Min(i => i.Quantidade > 0 ? i.EmEstoque / i.Quantidade : 0);
    }

    /// <summary>Um produto dentro do combo, com a quantidade que vem nele.</summary>
    public class ItemCombo
    {
        public int IdProduto { get; set; }
        public string Produto { get; set; } = "";
        public int Quantidade { get; set; } = 1;
        public decimal PrecoUnitario { get; set; }
        public int EmEstoque { get; set; }
        public bool ProdutoAtivo { get; set; } = true;

        public decimal Subtotal => Quantidade * PrecoUnitario;
    }
}
