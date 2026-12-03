using System.Security.Cryptography;
using System.Text;

namespace papelaria_gerenciador.Dados
{
    /// <summary>Funções de segurança usadas pelo sistema.</summary>
    public static class Seguranca
    {
        /// <summary>Gera o hash SHA-256 (hexadecimal minúsculo), igual ao SHA2(texto, 256) do MySQL.</summary>
        public static string HashSenha(string senha)
        {
            var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(senha));
            return Convert.ToHexString(bytes).ToLowerInvariant();
        }

        /// <summary>Compara dois hashes em tempo constante.</summary>
        public static bool HashesIguais(string a, string b) =>
            CryptographicOperations.FixedTimeEquals(Encoding.ASCII.GetBytes(a), Encoding.ASCII.GetBytes(b));
    }
}
