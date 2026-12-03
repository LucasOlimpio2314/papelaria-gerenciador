using System.Text.RegularExpressions;
using MySql.Data.MySqlClient;

namespace papelaria_gerenciador.Dados
{
    /// <summary>Validações de campos e tradução de erros do MySQL para mensagens amigáveis.</summary>
    public static class Validacao
    {
        public static readonly string[] Ufs =
        {
            "AC", "AL", "AP", "AM", "BA", "CE", "DF", "ES", "GO", "MA", "MT", "MS", "MG", "PA",
            "PB", "PR", "PE", "PI", "RJ", "RN", "RS", "RO", "RR", "SC", "SP", "SE", "TO"
        };

        public static string ApenasDigitos(string? texto) =>
            new((texto ?? "").Where(char.IsDigit).ToArray());

        /// <summary>Retorna null para texto vazio (para gravar NULL no banco).</summary>
        public static string? VazioParaNulo(string? texto) =>
            string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();

        /// <summary>Valida CPF (11 dígitos e dígitos verificadores).</summary>
        public static bool CpfValido(string? cpf)
        {
            var d = ApenasDigitos(cpf);
            if (d.Length != 11 || d.Distinct().Count() == 1)
                return false;

            int Digito(int tamanho)
            {
                int soma = 0;
                for (int i = 0; i < tamanho; i++)
                    soma += (d[i] - '0') * (tamanho + 1 - i);
                int resto = soma % 11;
                return resto < 2 ? 0 : 11 - resto;
            }

            return Digito(9) == d[9] - '0' && Digito(10) == d[10] - '0';
        }

        /// <summary>Valida CNPJ (14 dígitos e dígitos verificadores).</summary>
        public static bool CnpjValido(string? cnpj)
        {
            var d = ApenasDigitos(cnpj);
            if (d.Length != 14 || d.Distinct().Count() == 1)
                return false;

            int Digito(int tamanho)
            {
                int[] pesos = tamanho == 12
                    ? new[] { 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 }
                    : new[] { 6, 5, 4, 3, 2, 9, 8, 7, 6, 5, 4, 3, 2 };
                int soma = 0;
                for (int i = 0; i < tamanho; i++)
                    soma += (d[i] - '0') * pesos[i];
                int resto = soma % 11;
                return resto < 2 ? 0 : 11 - resto;
            }

            return Digito(12) == d[12] - '0' && Digito(13) == d[13] - '0';
        }

        public static bool EmailValido(string? email) =>
            !string.IsNullOrWhiteSpace(email) &&
            Regex.IsMatch(email.Trim(), @"^[^@\s]+@[^@\s]+\.[^@\s]+$");

        /// <summary>Converte exceções do MySQL em mensagens compreensíveis para o usuário.</summary>
        public static string MensagemErro(Exception ex)
        {
            if (ex is MySqlException m)
            {
                return m.Number switch
                {
                    1062 => "Já existe um registro com esse valor: " + CampoDuplicado(m.Message),
                    1451 => "Este registro não pode ser excluído porque está sendo usado em outro cadastro.",
                    1452 => "Registro relacionado não encontrado.",
                    3819 => "Um dos valores informados não é permitido (regra do banco: " + Restricao(m.Message) + ").",
                    1042 or 1045 => "Não foi possível conectar ao banco de dados.",
                    _ => "Erro no banco de dados: " + m.Message,
                };
            }
            return ex.Message;
        }

        private static string CampoDuplicado(string mensagem)
        {
            // "Duplicate entry 'valor' for key 'tabela.uq_...'": olha só o nome da chave, não o valor digitado
            var chave = mensagem.LastIndexOf("for key", StringComparison.OrdinalIgnoreCase);
            if (chave >= 0) mensagem = mensagem[chave..].ToLowerInvariant();
            if (mensagem.Contains("cpf")) return "CPF.";
            if (mensagem.Contains("cnpj")) return "CNPJ.";
            if (mensagem.Contains("codigo")) return "código de barras.";
            if (mensagem.Contains("login")) return "login.";
            if (mensagem.Contains("nome")) return "nome.";
            return mensagem;
        }

        private static string Restricao(string mensagem)
        {
            var m = Regex.Match(mensagem, "'([a-z_]+)'");
            return m.Success ? m.Groups[1].Value : mensagem;
        }
    }
}
