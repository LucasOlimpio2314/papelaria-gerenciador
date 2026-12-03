using System.Globalization;
using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>Painel "Início": indicadores do dia/mês, estoque baixo e últimas vendas.</summary>
    public partial class UcDashboard : UserControl
    {
        private static readonly CultureInfo PtBr = new("pt-BR");
        private readonly DashboardDAO _dao = new();

        private readonly Label _valorVendasHoje, _detalheVendasHoje;
        private readonly Label _valorVendasMes, _detalheVendasMes;
        private readonly Label _valorProdutos;
        private readonly Label _valorEstoqueBaixo;
        private readonly Label _valorClientes;
        private readonly GraficoBarras _grafico = new()
        {
            Dock = DockStyle.Fill,
            Titulo = "Vendas dos últimos 30 dias",
            TextoVazio = "Nenhuma venda nos últimos 30 dias.",
        };

        public UcDashboard()
        {
            InitializeComponent();

            var nome = Sessao.UsuarioLogado?.Nome.Split(' ')[0] ?? "";
            lblTitulo.Text = $"Olá, {nome}";
            lblData.Text = DateTime.Now.ToString("dddd, dd 'de' MMMM 'de' yyyy", PtBr);
            Tema.EstilizarBotaoSecundario(btnAtualizar);
            Tema.EstilizarGrade(dgvEstoqueBaixo);
            Tema.EstilizarGrade(dgvUltimasVendas);

            (_valorVendasHoje, _detalheVendasHoje) = CriarCartao("Vendas hoje", Tema.Verde);
            (_valorVendasMes, _detalheVendasMes) = CriarCartao("Vendas no mês", Tema.Texto);
            (_valorProdutos, _) = CriarCartao("Produtos ativos", Tema.Texto);
            (_valorEstoqueBaixo, _) = CriarCartao("Precisam repor", Tema.Vermelho);
            (_valorClientes, _) = CriarCartao("Clientes ativos", Tema.Texto);

            Tema.BordaFina(pnlEstoque);
            Tema.BordaFina(pnlVendas);
            Tema.TextoVazio(dgvEstoqueBaixo, "Nenhum produto com estoque baixo.");
            Tema.TextoVazio(dgvUltimasVendas, "Nenhuma venda registrada ainda.");
            lblEstoqueVazio.Visible = lblVendasVazio.Visible = false;
            Rotulos.TraduzirColunas(dgvUltimasVendas, "Situação");

            // ---- gráfico de vendas por dia (linha de cima, ocupando as duas colunas) ----
            var pnlGrafico = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(4), Margin = new Padding(0, 0, 0, 16) };
            Tema.BordaFina(pnlGrafico);
            pnlGrafico.Controls.Add(_grafico);
            tlpListas.SuspendLayout();
            tlpListas.Controls.Remove(pnlEstoque);
            tlpListas.Controls.Remove(pnlVendas);
            tlpListas.RowStyles.Clear();
            tlpListas.RowCount = 2;
            tlpListas.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));
            tlpListas.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));
            tlpListas.Controls.Add(pnlGrafico, 0, 0);
            tlpListas.SetColumnSpan(pnlGrafico, 2);
            tlpListas.Controls.Add(pnlEstoque, 0, 1);
            tlpListas.Controls.Add(pnlVendas, 1, 1);
            tlpListas.ResumeLayout();

            // ---- "O que você quer fazer?" (atalhos para as tarefas mais comuns) ----
            var acoes = new Panel { Dock = DockStyle.Top, Height = 116 };
            var titulo = TelaBase.Secao("O que você quer fazer?");
            titulo.Dock = DockStyle.Top;
            _flpAcoes.Dock = DockStyle.Top;
            _flpAcoes.Height = 64;
            _flpAcoes.WrapContents = false;
            acoes.Controls.Add(_flpAcoes);
            acoes.Controls.Add(titulo);
            Controls.Add(acoes);
            Controls.SetChildIndex(acoes, Controls.GetChildIndex(pnlCabecalho));
        }

        private readonly FlowLayoutPanel _flpAcoes = new();
        private Action<string>? _abrir;

        /// <summary>Mostra os atalhos das tarefas que o perfil logado pode fazer.</summary>
        public void ConfigurarAtalhos(IEnumerable<string> telasPermitidas, Action<string> abrir)
        {
            _abrir = abrir;
            var permitidas = telasPermitidas.ToHashSet();
            var atalhos = new (string icone, string texto, string tela)[]
            {
                ("", "Fazer uma venda   F2", "Nova venda"),
                ("", "Dar entrada em mercadoria", "Entrada e saída"),
                ("", "Consultar estoque", "Consulta de estoque"),
                ("", "Cadastrar cliente", "Clientes"),
                ("", "Cadastrar produto", "Produtos"),
            };
            foreach (var (icone, texto, tela) in atalhos.Where(a => permitidas.Contains(a.tela)).Take(4))
                _flpAcoes.Controls.Add(CriarAtalho(icone, texto, tela));
        }

        private Button CriarAtalho(string icone, string texto, string tela)
        {
            var b = new Button
            {
                Text = texto,
                Size = new Size(230, 52),
                Margin = new Padding(0, 4, 12, 0),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(42, 0, 0, 0),
            };
            Tema.EstilizarBotaoSecundario(b);
            var fonteIcone = new Font("Segoe MDL2 Assets", 14F);
            b.Paint += (_, e) => TextRenderer.DrawText(e.Graphics, icone, fonteIcone, new Rectangle(12, 0, 30, b.Height),
                Tema.Primaria, TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            b.Click += (_, _) => _abrir?.Invoke(tela);
            return b;
        }

        private async void UcDashboard_Load(object? sender, EventArgs e) => await CarregarAsync();

        private async void BtnAtualizar_Click(object? sender, EventArgs e) => await CarregarAsync();

        private async Task CarregarAsync()
        {
            btnAtualizar.Enabled = false;
            lblMensagem.Text = "Carregando...";
            try
            {
                var (ind, estoque, vendas, porDia) = await Task.Run(() =>
                    (_dao.ObterIndicadores(), _dao.ListarEstoqueBaixo(), _dao.ListarUltimasVendas(), _dao.VendasPorDia(30)));
                if (IsDisposed) return;

                _valorVendasHoje.Text = ind.VendasHojeValor.ToString("C", PtBr);
                _detalheVendasHoje.Text = Plural(ind.VendasHojeQtd, "venda", "vendas");
                _valorVendasMes.Text = ind.VendasMesValor.ToString("C", PtBr);
                _detalheVendasMes.Text = Plural(ind.VendasMesQtd, "venda", "vendas");
                _valorProdutos.Text = ind.ProdutosAtivos.ToString(PtBr);
                _valorEstoqueBaixo.Text = ind.ProdutosEstoqueBaixo.ToString(PtBr);
                _valorClientes.Text = ind.ClientesAtivos.ToString(PtBr);

                _grafico.Definir(porDia.Select(d => (d.dia.ToString("dd/MM", PtBr), d.valor)));
                dgvEstoqueBaixo.DataSource = estoque;
                dgvUltimasVendas.DataSource = vendas;
                FormatarColunas();

                                                lblMensagem.Text = $"Atualizado às {DateTime.Now:HH:mm}";
            }
            catch (Exception ex)
            {
                if (IsDisposed) return;
                lblMensagem.Text = "Erro ao carregar o painel: " + ex.Message;
            }
            finally
            {
                if (!IsDisposed) btnAtualizar.Enabled = true;
            }
        }

        private void FormatarColunas()
        {
            if (dgvEstoqueBaixo.Columns.Count > 0)
            {
                dgvEstoqueBaixo.Columns["Produto"]!.FillWeight = 200;
                foreach (var c in new[] { "Qtd.", "Mínimo" })
                {
                    dgvEstoqueBaixo.Columns[c]!.FillWeight = 50;
                    dgvEstoqueBaixo.Columns[c]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
            if (dgvUltimasVendas.Columns.Count > 0)
            {
                dgvUltimasVendas.Columns["Nº"]!.FillWeight = 35;
                dgvUltimasVendas.Columns["Data"]!.DefaultCellStyle.Format = "dd/MM/yyyy HH:mm";
                dgvUltimasVendas.Columns["Total"]!.DefaultCellStyle.Format = "C2";
                dgvUltimasVendas.Columns["Total"]!.DefaultCellStyle.FormatProvider = PtBr;
                dgvUltimasVendas.Columns["Total"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
        }

        /// <summary>Destaques: estoque zerado em vermelho; venda cancelada em cinza.</summary>
        private void DgvEstoqueBaixo_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0 || dgvEstoqueBaixo.Columns[e.ColumnIndex].Name != "Qtd.") return;
            if (e.Value is int qtd && qtd == 0)
            {
                e.CellStyle!.ForeColor = Tema.Vermelho;
                e.CellStyle.Font = new Font(dgvEstoqueBaixo.Font, FontStyle.Bold);
            }
        }

        private void DgvUltimasVendas_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dgvUltimasVendas.Rows[e.RowIndex].Cells["Situação"].Value as string == "CANCELADA")
                e.CellStyle!.ForeColor = Tema.TextoSecundario;
        }

        /// <summary>Cria um cartão de indicador e devolve os rótulos de valor e de detalhe.</summary>
        private (Label valor, Label detalhe) CriarCartao(string titulo, Color cor)
        {
            var (cartao, valor, detalhe) = TelaBase.Indicador(titulo, cor);
            flpCartoes.Controls.Add(cartao);
            return (valor, detalhe);
        }

        private static string Plural(int n, string singular, string plural) =>
            $"{n} {(n == 1 ? singular : plural)}";
    }
}
