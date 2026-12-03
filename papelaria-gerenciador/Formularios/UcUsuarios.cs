using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>Cadastro de usuários do sistema: perfil de acesso, senha e ativação (somente ADMIN).</summary>
    public class UcUsuarios : TelaCadastro<Usuario>
    {
        private readonly UsuarioDAO _dao = new();

        private readonly CheckBox chkInativos = Opcao("Mostrar inativos");
        private readonly TextBox txtNome = new() { MaxLength = 100 };
        private readonly TextBox txtLogin = new() { MaxLength = 40 };
        private readonly ComboBox cboPerfil = Lista(Enum.GetValues<PerfilUsuario>()
            .Select(p => (object)new Opcao(p.ToString(), FrmPrincipal.NomePerfil(p))).ToArray());
        private readonly Label lblPerfil = new()
        {
            AutoSize = false, Size = new Size(PainelEdicao.Inteira, 40), Margin = new Padding(0, 0, 0, 8),
            ForeColor = Tema.TextoSecundario,
        };
        private readonly TextBox txtSenha = new() { UseSystemPasswordChar = true, MaxLength = 100 };
        private readonly TextBox txtConfirmacao = new() { UseSystemPasswordChar = true, MaxLength = 100 };
        private readonly Label lblDicaSenha = PainelEdicao.Info();
        private readonly Button btnSituacao;

        public UcUsuarios() : base("Usuários", "usuário", false, "Nome ou login")
        {
            Filtros.Controls.Add(chkInativos);
            chkInativos.CheckedChanged += (_, _) => Filtrar();
            cboPerfil.SelectedIndexChanged += (_, _) => lblPerfil.Text = DescricaoPerfil();

            btnSituacao = PainelEdicao.AcaoPerigo("Inativar usuário", (_, _) => AlterarSituacao());
            Painel.Adicionar(
                Campo("Nome *", txtNome, PainelEdicao.Inteira),
                Linha(Campo("Login *", txtLogin, PainelEdicao.Meia), Campo("Perfil de acesso *", cboPerfil, PainelEdicao.Meia)),
                lblPerfil,
                Linha(Campo("Senha", txtSenha, PainelEdicao.Meia), Campo("Repita a senha", txtConfirmacao, PainelEdicao.Meia)),
                lblDicaSenha,
                btnSituacao);

            Tema.AdicionarColuna(Tabela, nameof(Usuario.Nome), "Nome", 180);
            Tema.AdicionarColuna(Tabela, nameof(Usuario.Login), "Login", 90);
            Tema.AdicionarColuna(Tabela, nameof(Usuario.Perfil), "Perfil", 80);
            Tema.AdicionarColuna(Tabela, nameof(Usuario.CriadoEm), "Criado em", 80, "dd/MM/yyyy");
            Tema.AdicionarColuna(Tabela, nameof(Usuario.Situacao), "Situação", 60);
            Tabela.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0) return;
                if (Tabela.Columns[e.ColumnIndex].Name == nameof(Usuario.Perfil) && e.Value is PerfilUsuario p)
                {
                    e.Value = FrmPrincipal.NomePerfil(p);
                    e.FormattingApplied = true;
                }
                if (Tabela.Rows[e.RowIndex].DataBoundItem is Usuario { Ativo: false })
                    e.CellStyle!.ForeColor = Tema.TextoSecundario;
            };
            Montar();
        }

        private PerfilUsuario PerfilEscolhido => Enum.Parse<PerfilUsuario>(((Opcao)cboPerfil.SelectedItem!).Valor);

        private string DescricaoPerfil() => PerfilEscolhido switch
        {
            PerfilUsuario.ADMIN => "Acesso a tudo, inclusive cadastro de usuários.",
            PerfilUsuario.GERENTE => "Acesso a tudo, menos cadastro de usuários. Pode cancelar vendas.",
            PerfilUsuario.VENDEDOR => "Faz vendas, cadastra clientes e consulta produtos e estoque.",
            PerfilUsuario.ESTOQUISTA => "Cuida de produtos, categorias, fornecedores e entrada/saída de estoque.",
            _ => "",
        };

        private void SelecionarPerfil(PerfilUsuario p) =>
            cboPerfil.SelectedItem = cboPerfil.Items.Cast<Opcao>().First(o => o.Valor == p.ToString());

        protected override List<Usuario> Listar() => _dao.Listar(TxtPesquisa.Text, chkInativos.Checked);
        protected override int Id(Usuario u) => u.IdUsuario;

        protected override void Limpar()
        {
            txtNome.Clear(); txtLogin.Clear(); txtSenha.Clear(); txtConfirmacao.Clear();
            SelecionarPerfil(PerfilUsuario.VENDEDOR);
            lblDicaSenha.Text = "Senha obrigatória, com pelo menos 6 caracteres.";
            btnSituacao.Visible = false;
        }

        protected override void Preencher(Usuario u)
        {
            txtNome.Text = u.Nome;
            txtLogin.Text = u.Login;
            SelecionarPerfil(u.Perfil);
            txtSenha.Clear(); txtConfirmacao.Clear();
            lblDicaSenha.Text = "Deixe a senha em branco para manter a atual.";
            btnSituacao.Visible = true;
            btnSituacao.Text = u.Ativo ? "Inativar usuário" : "Reativar usuário";
            btnSituacao.ForeColor = u.Ativo ? Tema.Vermelho : Tema.Verde;
        }

        protected override Usuario? LerFormulario()
        {
            var nome = txtNome.Text.Trim();
            var login = txtLogin.Text.Trim().ToLowerInvariant();
            var senha = txtSenha.Text;
            if (nome.Length < 3) { Erro("Informe o nome.", txtNome); return null; }
            if (login.Length < 3 || login.Any(char.IsWhiteSpace)) { Erro("Login inválido: mínimo 3 caracteres, sem espaços.", txtLogin); return null; }
            if (Selecionado == null && senha.Length == 0) { Erro("Informe a senha.", txtSenha); return null; }
            if (senha.Length > 0 && senha.Length < 6) { Erro("A senha deve ter pelo menos 6 caracteres.", txtSenha); return null; }
            if (senha != txtConfirmacao.Text) { Erro("As duas senhas não são iguais. Digite novamente.", txtConfirmacao); return null; }

            var perfil = PerfilEscolhido;
            if (Selecionado?.IdUsuario == Sessao.UsuarioLogado?.IdUsuario && perfil != PerfilUsuario.ADMIN)
            {
                Erro("Você não pode tirar o perfil Administrador do seu próprio usuário.", cboPerfil);
                return null;
            }
            return new Usuario { IdUsuario = Selecionado?.IdUsuario ?? 0, Nome = nome, Login = login, Perfil = perfil };
        }

        protected override void Gravar(Usuario u, bool novo) =>
            _dao.Salvar(u, txtSenha.Text.Length > 0 ? txtSenha.Text : null);

        private void AlterarSituacao()
        {
            if (Selecionado is not { } u) return;
            if (u.Ativo && MessageBox.Show(this,
                    $"Inativar o usuário \"{u.Login}\"?\nEle não conseguirá mais entrar no sistema.",
                    "Inativar usuário", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                _dao.AlterarSituacao(u.IdUsuario, !u.Ativo, u.Login);
                AtualizarDepoisDe(u.IdUsuario, u.Ativo ? "Usuário inativado." : "Usuário reativado.");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }
    }
}
