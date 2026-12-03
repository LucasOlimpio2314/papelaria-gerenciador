namespace papelaria_gerenciador.Models
{
    /// <summary>Item do carrinho na tela de venda (vira um registro de itens_venda).</summary>
    public class ItemVenda
    {
        public int IdProduto { get; set; }
        public string Produto { get; set; } = "";
        public int Quantidade { get; set; }
        public decimal PrecoUnitario { get; set; }
        /// <summary>% de desconto da promoção aplicada ao item.</summary>
        public decimal PercentualDesconto { get; set; }
        /// <summary>Estoque disponível no momento em que o item foi adicionado.</summary>
        public int Disponivel { get; set; }

        // ---- quando o item é um combo/kit ----
        /// <summary>Preenchido quando o item é um combo (então IdProduto = 0).</summary>
        public int? IdCombo { get; set; }
        /// <summary>Preço de um combo inteiro.</summary>
        public decimal PrecoCombo { get; set; }
        /// <summary>Produtos de UM combo (multiplicados pela quantidade ao gravar a venda).</summary>
        public List<ItemCombo> Componentes { get; set; } = new();
        public bool EhCombo => IdCombo != null;

        public decimal Bruto => Quantidade * PrecoUnitario;
        /// <summary>Promoção do produto, ou, no combo, a diferença entre o preço normal e o preço do combo.</summary>
        public decimal Desconto => DescontoFixo ?? (EhCombo
            ? Math.Max(0, Bruto - Quantidade * PrecoCombo)
            : Math.Round(Bruto * PercentualDesconto / 100, 2));
        /// <summary>Desconto já calculado em reais (usado ao gravar a venda, depois de abrir os combos).</summary>
        public decimal? DescontoFixo { get; set; }
        public decimal Subtotal => Bruto - Desconto;
    }
}
