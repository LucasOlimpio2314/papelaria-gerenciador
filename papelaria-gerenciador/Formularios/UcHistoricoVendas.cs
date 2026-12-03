using System.Data;
using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>Histórico de vendas com filtros, itens da venda e cancelamento (devolve ao estoque).</summary>
    public class UcHistoricoVendas : TelaBase
    {
        private readonly VendaDAO _dao = new();
        private readonly bool _podeCancelar = Sessao.UsuarioLogado?.Perfil is PerfilUsuario.ADMIN or PerfilUsuario.GERENTE;
        private readonly System.Windows.Forms.Timer _tmrPesquisa = new() { Interval = 300 };

        private readonly FiltroPeriodo filtroPeriodo = new(2);
        private readonly ComboBox cboStatus = Lista(new Opcao("", "Todas"), new Opcao("CONCLUIDA", "Concluídas"), new Opcao("CANCELADA", "Canceladas"));
        private readonly TextBox txtFiltro = CaixaBusca("Nº da venda, cliente ou vendedor");
        private readonly Label lblResumo = new() { AutoSize = true, Margin = new Padding(8, 28, 0, 0), ForeColor = Tema.TextoSecundario };
        private readonly DataGridView dgvVendas = Grade();
        private readonly DataGridView dgvItens = Grade();
        private readonly Label lblTituloItens = Secao("Itens da venda");
        private readonly Button btnCancelar;

        public UcHistoricoVendas() : base("Histórico de vendas", "Clique em uma venda para ver os itens.")
        {
            btnCancelar = new Button { Text = "Cancelar venda selecionada", Width = 220, Enabled = false };
            Tema.EstilizarBotaoPerigo(btnCancelar);
            btnCancelar.Click += (_, _) => CancelarVenda();
            if (_podeCancelar)
            {
                AcaoTopo(btnCancelar);
                LblDica.Text += " Para desfazer uma venda (devolvendo os produtos ao estoque), selecione-a e clique em Cancelar venda.";
            }

            BotoesExportar(() => new Exportacao.DadosExportacao
            {
                Titulo = "Histórico de vendas",
                Subtitulo = $"Período: {filtroPeriodo.Inicio:dd/MM/yyyy} a {filtroPeriodo.Fim:dd/MM/yyyy}  ·  Situação: {cboStatus.Text}" +
                            (txtFiltro.Text.Trim().Length > 0 ? $"  ·  Pesquisa: {txtFiltro.Text.Trim()}" : ""),
                Indicadores = new() { ("Resumo", lblResumo.Text.Replace("  ·  ", " · ")) },
                Grade = dgvVendas,
                NomeArquivo = $"historico_vendas_{filtroPeriodo.Inicio:yyyyMMdd}_{filtroPeriodo.Fim:yyyyMMdd}",
            });

            AdicionarTopo(Linha(filtroPeriodo, Campo("Situação", cboStatus, 130), Campo("Pesquisar", txtFiltro, 260), lblResumo));
            Espaco(4);

            var itens = new Panel { Dock = DockStyle.Bottom, Height = 230, Padding = new Padding(0, 12, 0, 0) };
            lblTituloItens.Dock = DockStyle.Top;
            dgvItens.Dock = DockStyle.Fill;
            Tema.TextoVazio(dgvItens, "Selecione uma venda acima para ver os itens.");
            itens.Controls.Add(dgvItens);
            itens.Controls.Add(lblTituloItens);
            Controls.Add(itens);
            itens.BringToFront();

            AdicionarCorpo(dgvVendas);
            Tema.TextoVazio(dgvVendas, "Nenhuma venda no período escolhido.");
            Rotulos.TraduzirColunas(dgvVendas, "Pagamento");
            dgvVendas.SelectionChanged += (_, _) => CarregarItens();
            dgvVendas.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0) return;
                var cancelada = dgvVendas.Rows[e.RowIndex].Cells["Situação"].Value as string == "CANCELADA";
                if (cancelada) e.CellStyle!.ForeColor = Tema.TextoSecundario;
                if (dgvVendas.Columns[e.ColumnIndex].Name == "Situação")
                {
                    e.Value = cancelada ? "Cancelada" : "Concluída";
                    e.CellStyle!.ForeColor = cancelada ? Tema.Vermelho : Tema.Verde;
                    e.FormattingApplied = true;
                }
            };

            filtroPeriodo.Alterado += (_, _) => Carregar();
            cboStatus.SelectedIndexChanged += (_, _) => Carregar();
            txtFiltro.TextChanged += (_, _) => { _tmrPesquisa.Stop(); _tmrPesquisa.Start(); };
            _tmrPesquisa.Tick += (_, _) => { _tmrPesquisa.Stop(); Carregar(); };
            Load += (_, _) => Carregar();
        }

        private void Carregar()
        {
            try
            {
                var status = ((Opcao)cboStatus.SelectedItem!).Valor;
                var tabela = _dao.Historico(filtroPeriodo.Inicio, filtroPeriodo.Fim, status.Length == 0 ? null : status, txtFiltro.Text);
                dgvVendas.DataSource = tabela;
                FormatarData(dgvVendas, "Data");
                FormatarMoeda(dgvVendas, "Subtotal", "Desconto", "Total");
                AlinharDireita(dgvVendas, "Nº", "Itens");
                if (dgvVendas.Columns["Nº"] is { } num) num.FillWeight = 40;

                var concluidas = tabela.AsEnumerable().Where(r => (string)r["Situação"] == "CONCLUIDA").ToList();
                lblResumo.Text = $"{tabela.Rows.Count} venda(s)  ·  {concluidas.Sum(r => (decimal)r["Total"]):C2} em vendas concluídas";
                CarregarItens();
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        private int? VendaSelecionada =>
            dgvVendas.CurrentRow?.DataBoundItem is DataRowView r ? Convert.ToInt32(r["Nº"]) : null;

        private void CarregarItens()
        {
            try
            {
                var id = VendaSelecionada;
                dgvItens.DataSource = id == null ? null : _dao.Itens(id.Value);
                FormatarMoeda(dgvItens, "Preço", "Desconto", "Subtotal");
                AlinharDireita(dgvItens, "Qtd.");
                lblTituloItens.Text = id == null ? "Itens da venda" : $"Itens da venda nº {id}";
                btnCancelar.Enabled = id != null && dgvVendas.CurrentRow!.Cells["Situação"].Value as string == "CONCLUIDA";
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        private void CancelarVenda()
        {
            if (VendaSelecionada is not int id) { Erro("Selecione uma venda na lista."); return; }
            if (dgvVendas.CurrentRow!.Cells["Situação"].Value as string == "CANCELADA") { Erro("Esta venda já está cancelada."); return; }

            var motivo = Dialogo.PedirTexto(this, "Cancelar venda",
                $"Por que a venda nº {id} está sendo cancelada?\nOs produtos voltarão para o estoque.", "Cancelar venda");
            if (motivo == null) return;

            try
            {
                _dao.Cancelar(id, motivo);
                Carregar();
                Sucesso($"Venda nº {id} cancelada e produtos devolvidos ao estoque.");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        protected override bool Atalho(Keys tecla)
        {
            if (tecla == (Keys.Control | Keys.F)) { txtFiltro.Focus(); return true; }
            return false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _tmrPesquisa.Dispose();
            base.Dispose(disposing);
        }
    }
}
