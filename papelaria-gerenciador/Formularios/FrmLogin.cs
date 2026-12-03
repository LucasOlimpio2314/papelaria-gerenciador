using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Versionamento;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>
    /// Tela de login. Mostra a versão do sistema e só devolve DialogResult.OK
    /// quando o usuário é autenticado (o usuário fica em Sessao.UsuarioLogado).
    /// </summary>
    public partial class FrmLogin : Form
    {
        private const int MaxTentativas = 3;

        private readonly UsuarioDAO _usuarioDao = new();
        private int _tentativas;

        public FrmLogin()
        {
            InitializeComponent();
            lblVersao.Text = $"Versão {VersaoSistema.Atual}";
        }

        private void BtnEntrar_Click(object? sender, EventArgs e)
        {
            lblErro.Text = "";

            // Validação dos campos obrigatórios
            if (string.IsNullOrWhiteSpace(txtUsuario.Text))
            {
                MostrarErro("Informe o usuário.", txtUsuario);
                return;
            }
            if (string.IsNullOrEmpty(txtSenha.Text))
            {
                MostrarErro("Informe a senha.", txtSenha);
                return;
            }

            try
            {
                Cursor = Cursors.WaitCursor;
                var resultado = _usuarioDao.Autenticar(txtUsuario.Text, txtSenha.Text, out var usuario);

                switch (resultado)
                {
                    case ResultadoLogin.Sucesso:
                        Sessao.Iniciar(usuario!);
                        DialogResult = DialogResult.OK;
                        Close();
                        return;

                    case ResultadoLogin.UsuarioInativo:
                        MostrarErro("Usuário inativo. Procure o administrador.", txtUsuario);
                        return;

                    default:
                        _tentativas++;
                        if (_tentativas >= MaxTentativas)
                        {
                            MessageBox.Show(this, "Número máximo de tentativas atingido. O sistema será fechado.",
                                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            DialogResult = DialogResult.Cancel;
                            Close();
                            return;
                        }
                        txtSenha.Clear();
                        MostrarErro($"Usuário ou senha inválidos. Tentativa {_tentativas} de {MaxTentativas}.", txtSenha);
                        return;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Não foi possível conectar ao banco de dados.\n\n" + ex.Message,
                    Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                Cursor = Cursors.Default;
            }
        }

        private void BtnSair_Click(object? sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }

        private void ChkMostrarSenha_CheckedChanged(object? sender, EventArgs e) =>
            txtSenha.UseSystemPasswordChar = !chkMostrarSenha.Checked;

        private void MostrarErro(string mensagem, Control campo)
        {
            lblErro.Text = mensagem;
            campo.Focus();
        }
    }
}
