using System.Data.Common;

namespace papelaria_gerenciador.Dados
{
    /// <summary>Atalhos para ler colunas que podem ser NULL.</summary>
    public static class LeitorExtensoes
    {
        public static string? TextoOuNulo(this DbDataReader r, string coluna)
        {
            var i = r.GetOrdinal(coluna);
            return r.IsDBNull(i) ? null : r.GetString(i);
        }
    }
}
