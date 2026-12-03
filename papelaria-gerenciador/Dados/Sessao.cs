using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Dados
{
    /// <summary>Guarda o usuário que fez login, para uso em todo o sistema.</summary>
    public static class Sessao
    {
        public static Usuario? UsuarioLogado { get; private set; }

        public static void Iniciar(Usuario usuario) => UsuarioLogado = usuario;

        public static void Encerrar() => UsuarioLogado = null;
    }
}
