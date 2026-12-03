namespace papelaria_gerenciador.Models
{
    /// <summary>Representa um registro da tabela fornecedores.</summary>
    public class Fornecedor
    {
        public int IdFornecedor { get; set; }
        public string RazaoSocial { get; set; } = "";
        public string? NomeFantasia { get; set; }
        /// <summary>Somente dígitos (14).</summary>
        public string Cnpj { get; set; } = "";
        public string? Email { get; set; }
        public string? Telefone { get; set; }
        public string? Endereco { get; set; }
        public string? Cidade { get; set; }
        public string? Uf { get; set; }
        public bool Ativo { get; set; } = true;
        public int QtdProdutos { get; set; }

        public string CnpjFormatado =>
            Cnpj is { Length: 14 } c ? $"{c[..2]}.{c[2..5]}.{c[5..8]}/{c[8..12]}-{c[12..]}" : Cnpj;

        public string Situacao => Ativo ? "Ativo" : "Inativo";
    }

    /// <summary>Produto fornecido por um fornecedor (tabela fornecedores_produtos, N:N).</summary>
    public class ProdutoFornecido
    {
        public int IdProduto { get; set; }
        public string Produto { get; set; } = "";
        public decimal PrecoCompra { get; set; }
        public int PrazoEntregaDias { get; set; }
    }
}
