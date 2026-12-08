using papelaria_gerenciador.Dados;

namespace papelaria_gerenciador.Tests;

public class ValidacaoTests
{
    [Theory]
    [InlineData("529.982.247-25", true)]
    [InlineData("52998224725", true)]
    [InlineData("529.982.247-24", false)]
    [InlineData("111.111.111-11", false)]
    [InlineData("123", false)]
    [InlineData(null, false)]
    public void CpfValido(string? cpf, bool esperado) =>
        Assert.Equal(esperado, Validacao.CpfValido(cpf));

    [Theory]
    [InlineData("11.222.333/0001-81", true)]
    [InlineData("11222333000181", true)]
    [InlineData("11.222.333/0001-80", false)]
    [InlineData("00.000.000/0000-00", false)]
    [InlineData(null, false)]
    public void CnpjValido(string? cnpj, bool esperado) =>
        Assert.Equal(esperado, Validacao.CnpjValido(cnpj));

    [Fact]
    public void ApenasDigitos_RemoveMascara() =>
        Assert.Equal("52998224725", Validacao.ApenasDigitos("529.982.247-25"));
}
