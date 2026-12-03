namespace papelaria_gerenciador.Models
{
    /// <summary>Representa um registro da tabela clientes.</summary>
    public class Cliente
    {
        public int IdCliente { get; set; }
        public string Nome { get; set; } = "";
        /// <summary>Somente dígitos (11) ou null.</summary>
        public string? Cpf { get; set; }
        public string? Email { get; set; }
        public string? Telefone { get; set; }
        public string? Endereco { get; set; }
        public string? Cidade { get; set; }
        public string? Uf { get; set; }
        public DateTime DataCadastro { get; set; }
        public bool Ativo { get; set; } = true;

        /// <summary>CPF formatado 000.000.000-00 para exibição.</summary>
        public string CpfFormatado =>
            Cpf is { Length: 11 } c ? $"{c[..3]}.{c[3..6]}.{c[6..9]}-{c[9..]}" : "";

        public string Situacao => Ativo ? "Ativo" : "Inativo";
    }
}
