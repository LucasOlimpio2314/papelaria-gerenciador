using System.Security.Cryptography;
using System.Text;

namespace papelaria_gerenciador.Dados
{
    /// <summary>
    /// Hash e verificação de senhas.
    /// Formato gravado no banco: <c>pbkdf2-sha256$iteracoes$salt$hash</c> (salt e hash em Base64).
    /// Hashes antigos (SHA-256 puro, 64 caracteres hexadecimais) ainda são aceitos no login
    /// e são convertidos para PBKDF2 automaticamente (ver <see cref="DAO.UsuarioDAO.Autenticar"/>).
    /// </summary>
    public static class Seguranca
    {
        private const string Prefixo = "pbkdf2-sha256";
        /// <summary>Iterações recomendadas pela OWASP para PBKDF2-HMAC-SHA256.</summary>
        public const int Iteracoes = 600_000;
        private const int TamanhoSalt = 16;
        private const int TamanhoHash = 32;

        /// <summary>Gera o hash PBKDF2-SHA256 da senha, com salt aleatório.</summary>
        public static string HashSenha(string senha)
        {
            var salt = RandomNumberGenerator.GetBytes(TamanhoSalt);
            var hash = Rfc2898DeriveBytes.Pbkdf2(senha, salt, Iteracoes, HashAlgorithmName.SHA256, TamanhoHash);
            return $"{Prefixo}${Iteracoes}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
        }

        /// <summary>
        /// Confere a senha com o hash gravado (comparação em tempo constante).
        /// <paramref name="precisaAtualizar"/> indica hash em formato antigo ou com menos iterações.
        /// </summary>
        public static bool VerificarSenha(string senha, string armazenado, out bool precisaAtualizar)
        {
            precisaAtualizar = false;
            if (string.IsNullOrEmpty(armazenado))
                return false;

            var partes = armazenado.Split('$');
            if (partes.Length == 4 && partes[0] == Prefixo &&
                int.TryParse(partes[1], out var iteracoes) && iteracoes > 0)
            {
                byte[] salt, esperado;
                try
                {
                    salt = Convert.FromBase64String(partes[2]);
                    esperado = Convert.FromBase64String(partes[3]);
                }
                catch (FormatException)
                {
                    return false;
                }

                var calculado = Rfc2898DeriveBytes.Pbkdf2(senha, salt, iteracoes, HashAlgorithmName.SHA256, esperado.Length);
                var ok = CryptographicOperations.FixedTimeEquals(calculado, esperado);
                precisaAtualizar = ok && iteracoes < Iteracoes;
                return ok;
            }

            // Formato legado: SHA-256 em hexadecimal, igual ao SHA2(texto, 256) do MySQL
            if (armazenado.Length == 64)
            {
                var legado = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(senha))).ToLowerInvariant();
                var ok = CryptographicOperations.FixedTimeEquals(
                    Encoding.ASCII.GetBytes(legado), Encoding.ASCII.GetBytes(armazenado.ToLowerInvariant()));
                precisaAtualizar = ok;
                return ok;
            }

            return false;
        }

        /// <summary>
        /// Executa um PBKDF2 descartável. Usado quando o login não existe, para que a resposta
        /// leve o mesmo tempo e não revele quais logins são válidos.
        /// </summary>
        public static void SimularVerificacao(string senha) =>
            Rfc2898DeriveBytes.Pbkdf2(senha, new byte[TamanhoSalt], Iteracoes, HashAlgorithmName.SHA256, TamanhoHash);
    }
}
