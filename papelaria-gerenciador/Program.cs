using System.Globalization;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Formularios;
using papelaria_gerenciador.Versionamento;

namespace papelaria_gerenciador
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            // To customize application configuration such as set high DPI settings or default font,
            // see https://aka.ms/applicationconfiguration.
            ApplicationConfiguration.Initialize();

            // Datas, moeda e números no padrão brasileiro em todo o sistema
            var ptBr = new CultureInfo("pt-BR");
            CultureInfo.DefaultThreadCurrentCulture = ptBr;
            CultureInfo.DefaultThreadCurrentUICulture = ptBr;
            Thread.CurrentThread.CurrentCulture = ptBr;
            Thread.CurrentThread.CurrentUICulture = ptBr;

            // 1) Deixa o banco na mesma versão do sistema (classe VersaoSistema).
            try
            {
                new VersaoSistema().Atualizar();
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Gerenciador de Papelaria - Atualização do banco",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
                return; // banco não pôde ser atualizado: o sistema não abre
            }

            // 2) Login → tela principal (volta ao login quando o usuário clica em "Trocar usuário")
            while (true)
            {
                using (var login = new FrmLogin())
                {
                    if (login.ShowDialog() != DialogResult.OK)
                        return;
                }

                var principal = new FrmPrincipal();
                Application.Run(principal);
                Sessao.Encerrar();

                if (!principal.TrocarUsuario)
                    return;
            }
        }
    }
}
