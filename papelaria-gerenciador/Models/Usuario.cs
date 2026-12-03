namespace papelaria_gerenciador.Models
{
    /// <summary>Perfis de acesso do sistema (mesmos valores do ENUM da tabela usuarios).</summary>
    public enum PerfilUsuario
    {
        ADMIN,
        GERENTE,
        VENDEDOR,
        ESTOQUISTA
    }

    /// <summary>Representa um registro da tabela usuarios.</summary>
    public class Usuario
    {
        public int IdUsuario { get; set; }
        public string Nome { get; set; } = "";
        public string Login { get; set; } = "";
        public string SenhaHash { get; set; } = "";
        public PerfilUsuario Perfil { get; set; } = PerfilUsuario.VENDEDOR;
        public bool Ativo { get; set; } = true;
        public DateTime CriadoEm { get; set; }

        public string Situacao => Ativo ? "Ativo" : "Inativo";
    }
}
