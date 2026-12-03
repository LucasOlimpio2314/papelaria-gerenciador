using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;
using papelaria_gerenciador.Versionamento;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>
    /// Tela principal: menu lateral (filtrado pelo perfil) com o usuário logado embaixo
    /// e área de conteúdo onde as telas são abertas.
    /// </summary>
    public partial class FrmPrincipal : Form
    {
        /// <summary>Item do menu lateral.</summary>
        private sealed record ItemMenu(string Secao, string Icone, string Texto, Keys Atalho, Func<Control> CriarTela, PerfilUsuario[] Perfis);

        private static readonly PerfilUsuario[] Todos = Enum.GetValues<PerfilUsuario>();
        private const PerfilUsuario ADMIN = PerfilUsuario.ADMIN;
        private const PerfilUsuario GERENTE = PerfilUsuario.GERENTE;
        private const PerfilUsuario VENDEDOR = PerfilUsuario.VENDEDOR;
        private const PerfilUsuario ESTOQUISTA = PerfilUsuario.ESTOQUISTA;

        private readonly List<BotaoMenu> _botoes = new();
        private BotaoMenu? _botaoAtivo;

        /// <summary>True quando o usuário clicou em "Trocar usuário" (o Program volta ao login).</summary>
        public bool TrocarUsuario { get; private set; }

        public FrmPrincipal()
        {
            InitializeComponent();

            var usuario = Sessao.UsuarioLogado
                ?? throw new InvalidOperationException("Nenhum usuário logado.");

            Text = $"Papelaria  ·  {usuario.Nome}";
            lblVersao.Text = $"Gerenciador  ·  versão {VersaoSistema.Atual}";
            lblUsuario.Text = usuario.Nome;
            lblPerfil.Text = NomePerfil(usuario.Perfil);
            Tema.EstilizarBotaoSecundario(btnTrocarUsuario);
            Tema.EstilizarBotaoSecundario(btnSair);
            btnTrocarUsuario.Font = btnSair.Font = Tema.Fonte;

            MontarMenu(usuario.Perfil);
        }

        public static string NomePerfil(PerfilUsuario perfil) => perfil switch
        {
            PerfilUsuario.ADMIN => "Administrador",
            PerfilUsuario.GERENTE => "Gerente",
            PerfilUsuario.VENDEDOR => "Vendedor",
            PerfilUsuario.ESTOQUISTA => "Estoquista",
            _ => perfil.ToString(),
        };

        /// <summary>Lista de todas as telas do sistema e quem pode acessá-las.</summary>
        private static List<ItemMenu> ItensMenu() => new()
        {
            new("",          "", "Início",              Keys.None, () => new UcDashboard(), Todos),

            new("VENDAS",    "", "Nova venda",          Keys.F2,   () => new UcNovaVenda(), new[] { ADMIN, GERENTE, VENDEDOR }),
            new("VENDAS",    "", "Histórico de vendas", Keys.None, () => new UcHistoricoVendas(), new[] { ADMIN, GERENTE, VENDEDOR }),
            new("VENDAS",    "", "Relatório de vendas", Keys.None, () => new UcRelatorioVendas(), new[] { ADMIN, GERENTE }),

            new("ESTOQUE",   "", "Consulta de estoque", Keys.None, () => new UcConsultaEstoque(), Todos),
            new("ESTOQUE",   "", "Entrada e saída",     Keys.None, () => new UcMovimentacoes(), new[] { ADMIN, GERENTE, ESTOQUISTA }),

            new("CADASTROS", "", "Clientes",            Keys.None, () => new UcClientes(), new[] { ADMIN, GERENTE, VENDEDOR }),
            new("CADASTROS", "", "Produtos",            Keys.None, () => new UcProdutos(), Todos),
            new("CADASTROS", "", "Categorias",          Keys.None, () => new UcCategorias(), new[] { ADMIN, GERENTE, ESTOQUISTA }),
            new("CADASTROS", "", "Fornecedores",        Keys.None, () => new UcFornecedores(), new[] { ADMIN, GERENTE, ESTOQUISTA }),
            new("CADASTROS", "", "Combos e kits",       Keys.None, () => new UcCombos(), new[] { ADMIN, GERENTE }),
            new("CADASTROS", "", "Usuários",            Keys.None, () => new UcUsuarios(), new[] { ADMIN }),
        };

        private void MontarMenu(PerfilUsuario perfil)
        {
            flpMenu.SuspendLayout();
            string? secaoAtual = null;

            foreach (var item in ItensMenu().Where(i => i.Perfis.Contains(perfil)))
            {
                if (item.Secao != secaoAtual && item.Secao.Length > 0)
                    flpMenu.Controls.Add(CriarTituloSecao(item.Secao));
                secaoAtual = item.Secao;

                var botao = new BotaoMenu(item.Icone, item.Texto, item.Atalho == Keys.None ? null : item.Atalho.ToString())
                {
                    Tag = item,
                    Width = flpMenu.ClientSize.Width,
                    Margin = new Padding(0, 1, 0, 1),
                    Name = "mnu" + item.Texto.Replace(" ", ""),
                };
                botao.Click += (_, _) => AbrirItem(botao);
                flpMenu.Controls.Add(botao);
                _botoes.Add(botao);
            }
            flpMenu.ResumeLayout();

            if (_botoes.Count > 0)
                AbrirItem(_botoes[0]);
        }

        private Label CriarTituloSecao(string texto) => new()
        {
            Text = texto,
            AutoSize = false,
            Size = new Size(flpMenu.ClientSize.Width, 32),
            Margin = new Padding(0, 10, 0, 0),
            Padding = new Padding(22, 0, 0, 4),
            TextAlign = ContentAlignment.BottomLeft,
            Font = new Font("Segoe UI Semibold", 7.75F),
            ForeColor = Tema.TextoSecundario,
        };

        /// <summary>Abre uma tela pelo texto do menu (usado pelos atalhos do Início). Ignora se o perfil não tem acesso.</summary>
        public void Abrir(string texto)
        {
            var botao = _botoes.FirstOrDefault(b => b.Text == texto);
            if (botao != null) AbrirItem(botao);
        }

        private void AbrirItem(BotaoMenu botao)
        {
            if (botao == _botaoAtivo) return;   // já está aberta (não perde o que foi digitado)
            if (pnlConteudo.Controls.Count > 0 && pnlConteudo.Controls[0] is TelaBase atual && !atual.PodeSair())
                return;

            if (_botaoAtivo != null) _botaoAtivo.Ativo = false;
            botao.Ativo = true;
            _botaoAtivo = botao;

            var item = (ItemMenu)botao.Tag!;
            var tela = item.CriarTela();
            if (tela is UcDashboard inicio)
                inicio.ConfigurarAtalhos(_botoes.Select(b => b.Text), Abrir);
            AbrirTela(tela);
        }

        /// <summary>Substitui o conteúdo da área principal pela tela informada.</summary>
        private void AbrirTela(Control tela)
        {
            pnlConteudo.SuspendLayout();
            foreach (Control antigo in pnlConteudo.Controls.Cast<Control>().ToList())
                antigo.Dispose();
            pnlConteudo.Controls.Clear();

            tela.Dock = DockStyle.Fill;
            pnlConteudo.Controls.Add(tela);
            tela.Show();
            pnlConteudo.ResumeLayout();
            tela.SelectNextControl(tela, true, true, true, true);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var botao = _botoes.FirstOrDefault(b => ((ItemMenu)b.Tag!).Atalho == keyData && keyData != Keys.None);
            if (botao != null)
            {
                AbrirItem(botao);
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void PnlLateral_Paint(object? sender, PaintEventArgs e)
        {
            using var caneta = new Pen(Tema.Borda);
            e.Graphics.DrawLine(caneta, pnlLateral.Width - 1, 0, pnlLateral.Width - 1, pnlLateral.Height);
        }

        private void PnlUsuario_Paint(object? sender, PaintEventArgs e)
        {
            using var caneta = new Pen(Tema.Borda);
            e.Graphics.DrawLine(caneta, 16, 0, pnlUsuario.Width - 16, 0);
        }

        private bool PodeFecharTelaAtual() =>
            pnlConteudo.Controls.Count == 0 || pnlConteudo.Controls[0] is not TelaBase atual || atual.PodeSair();

        private void BtnTrocarUsuario_Click(object? sender, EventArgs e)
        {
            if (!PodeFecharTelaAtual()) return;
            TrocarUsuario = true;
            Close();
        }

        private void BtnSair_Click(object? sender, EventArgs e) => Close();

        private void FrmPrincipal_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (TrocarUsuario || e.CloseReason != CloseReason.UserClosing)
                return;

            if (!PodeFecharTelaAtual())
            {
                e.Cancel = true;
                return;
            }
            var resposta = MessageBox.Show(this, "Deseja sair do sistema?", "Sair",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (resposta != DialogResult.Yes)
                e.Cancel = true;
        }
    }
}
