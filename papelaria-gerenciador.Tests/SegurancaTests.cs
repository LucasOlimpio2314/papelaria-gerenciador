using System.Security.Cryptography;
using System.Text;
using papelaria_gerenciador.Dados;

namespace papelaria_gerenciador.Tests;

public class SegurancaTests
{
    [Fact]
    public void HashSenha_GeraFormatoPbkdf2ComSaltAleatorio()
    {
        // Arrange / Act
        var hash1 = Seguranca.HashSenha("admin123");
        var hash2 = Seguranca.HashSenha("admin123");

        // Assert
        Assert.StartsWith($"pbkdf2-sha256${Seguranca.Iteracoes}$", hash1);
        Assert.NotEqual(hash1, hash2); // salt diferente a cada hash
        Assert.True(hash1.Length <= 255);
    }

    [Fact]
    public void VerificarSenha_SenhaCorreta_RetornaVerdadeiroSemPedirAtualizacao()
    {
        var hash = Seguranca.HashSenha("S3nh@Forte");

        var ok = Seguranca.VerificarSenha("S3nh@Forte", hash, out var precisaAtualizar);

        Assert.True(ok);
        Assert.False(precisaAtualizar);
    }

    [Fact]
    public void VerificarSenha_SenhaErrada_RetornaFalso()
    {
        var hash = Seguranca.HashSenha("S3nh@Forte");

        var ok = Seguranca.VerificarSenha("s3nh@forte", hash, out var precisaAtualizar);

        Assert.False(ok);
        Assert.False(precisaAtualizar);
    }

    [Fact]
    public void VerificarSenha_HashLegadoSha256_AceitaEPedeAtualizacao()
    {
        // Mesmo valor que SHA2('admin123', 256) do MySQL gera nos dados de exemplo
        var legado = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("admin123"))).ToLowerInvariant();

        var ok = Seguranca.VerificarSenha("admin123", legado, out var precisaAtualizar);

        Assert.True(ok);
        Assert.True(precisaAtualizar);
    }

    [Fact]
    public void VerificarSenha_HashLegadoComSenhaErrada_RetornaFalso()
    {
        var legado = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("admin123"))).ToLowerInvariant();

        Assert.False(Seguranca.VerificarSenha("outra", legado, out _));
    }

    [Theory]
    [InlineData("")]
    [InlineData("lixo")]
    [InlineData("pbkdf2-sha256$abc$salt$hash")]
    [InlineData("pbkdf2-sha256$1000$***$***")]
    public void VerificarSenha_HashInvalido_RetornaFalso(string armazenado)
    {
        Assert.False(Seguranca.VerificarSenha("qualquer", armazenado, out _));
    }

    [Fact]
    public void VerificarSenha_HashComMenosIteracoes_PedeAtualizacao()
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2("senha", salt, 1_000, HashAlgorithmName.SHA256, 32);
        var armazenado = $"pbkdf2-sha256$1000${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";

        var ok = Seguranca.VerificarSenha("senha", armazenado, out var precisaAtualizar);

        Assert.True(ok);
        Assert.True(precisaAtualizar);
    }
}
