namespace papelaria_gerenciador.Models
{
    /// <summary>Representa um registro da tabela categorias.</summary>
    public class Categoria
    {
        public int IdCategoria { get; set; }
        public string Nome { get; set; } = "";
        public string? Descricao { get; set; }

        /// <summary>Quantidade de produtos da categoria (somente leitura, vem da consulta).</summary>
        public int QtdProdutos { get; set; }

        public override string ToString() => Nome;
    }
}
