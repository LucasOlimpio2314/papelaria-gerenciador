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

        public decimal Bruto => Quantidade * PrecoUnitario;
        public decimal Desconto => Math.Round(Bruto * PercentualDesconto / 100, 2);
        public decimal Subtotal => Bruto - Desconto;
    }
}
