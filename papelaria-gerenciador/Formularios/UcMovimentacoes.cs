using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>Entrada e saída manual de estoque (chegada de mercadoria, perdas, ajustes), com histórico.</summary>
    public class UcMovimentacoes : TelaBase
    {
        private static readonly Opcao[] MotivosEntrada =
        {
            new("COMPRA", "Chegada de mercadoria"),
            new("DEVOLUCAO", "Devolução de cliente"),
            new("AJUSTE", "Ajuste de contagem"),
        };
        private static readonly Opcao[] MotivosSaida =
        {
            new("PERDA", "Perda, quebra ou avaria"),
            new("AJUSTE", "Ajuste de contagem"),
        };

        private readonly EstoqueDAO _dao = new();
        private readonly ProdutoDAO _produtoDao = new();

        // ---- formulário ----
        private readonly PainelEdicao pnl = new("Registrar entrada ou saída");
        private readonly Segmentos segTipo = new(PainelEdicao.Meia, 40, 2, "Entrada  (+)", "Saída  (−)");
        private readonly ComboBox cboProduto = new()
        {
            DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems,
        };
        private readonly ComboBox cboMotivo = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly NumericUpDown nudQtd = Numero(1, 1000000, 0, 1);
        private readonly TextBox txtObs = new() { MaxLength = 255 };
        private readonly Label lblSaldo = new()
        {
            AutoSize = false, Size = new Size(PainelEdicao.Inteira, 48), Margin = new Padding(0, 0, 0, 8),
            Font = Tema.FonteNegrito, TextAlign = ContentAlignment.MiddleLeft,
        };

        // ---- histórico ----
        private readonly FiltroPeriodo filtroPeriodo = new(2);
        private readonly ComboBox cboFiltroTipo = Lista(new Opcao("", "Todas"), new Opcao("ENTRADA", "Só entradas"), new Opcao("SAIDA", "Só saídas"));
        private readonly DataGridView dgv = Grade();

        public UcMovimentacoes() : base("Entrada e saída de estoque",
            "Use Entrada quando chegar mercadoria e Saída para perdas ou quebras. As vendas já dão baixa no estoque sozinhas.")
        {
            var btnRegistrar = new Button { Text = "Registrar" };
            var btnLimpar = new Button { Text = "Limpar" };
            btnRegistrar.Click += (_, _) => Registrar();
            btnLimpar.Click += (_, _) => Limpar();
            pnl.Botoes(btnRegistrar, btnLimpar);
            pnl.Dica.Text = "Escolha entrada ou saída, o produto e a quantidade.";
            pnl.Adicionar(
                segTipo,
                Campo("Produto *  (digite para procurar)", cboProduto, PainelEdicao.Inteira),
                Linha(Campo("Quantidade *", nudQtd, 110), Campo("Motivo *", cboMotivo, 222)),
                lblSaldo,
                Campo("Observação (obrigatória no ajuste)", txtObs, PainelEdicao.Inteira));
            AdicionarLateral(pnl);

            AdicionarTopo(Linha(filtroPeriodo, Campo("Mostrar", cboFiltroTipo, 130)));
            var titulo = Secao("Últimas movimentações");
            AdicionarTopo(titulo);
            AdicionarCorpo(dgv);
            Tema.TextoVazio(dgv, "Nenhuma movimentação no período escolhido.");
            Rotulos.TraduzirColunas(dgv, "Motivo");

            segTipo.Alterado += (_, _) => { AtualizarMotivos(); MostrarSaldo(); };
            cboProduto.SelectedIndexChanged += (_, _) => MostrarSaldo();
            nudQtd.ValueChanged += (_, _) => MostrarSaldo();
            nudQtd.TextChanged += (_, _) => MostrarSaldo();
            filtroPeriodo.Alterado += (_, _) => CarregarHistorico();
            cboFiltroTipo.SelectedIndexChanged += (_, _) => CarregarHistorico();
            dgv.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || dgv.Columns[e.ColumnIndex].Name != "Tipo") return;
                var entrada = e.Value as string == "ENTRADA";
                e.CellStyle!.ForeColor = entrada ? Tema.Verde : Tema.Vermelho;
                e.Value = entrada ? "Entrada" : "Saída";
                e.FormattingApplied = true;
            };

            Load += (_, _) =>
            {
                AtualizarMotivos();
                CarregarProdutos();
                CarregarHistorico();
                cboProduto.Focus();
            };
        }

        private bool Entrada => segTipo.Selecionado == 0;

        private void AtualizarMotivos()
        {
            cboMotivo.Items.Clear();
            cboMotivo.Items.AddRange(Entrada ? MotivosEntrada : MotivosSaida);
            cboMotivo.SelectedIndex = 0;
        }

        private void CarregarProdutos(int? manterId = null)
        {
            try
            {
                cboProduto.DataSource = _produtoDao.Listar();
                cboProduto.DisplayMember = nameof(Produto.Nome);
                cboProduto.ValueMember = nameof(Produto.IdProduto);
                if (manterId != null) cboProduto.SelectedValue = manterId;
                MostrarSaldo();
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        /// <summary>Mostra o saldo atual e como ele fica depois da movimentação.</summary>
        private void MostrarSaldo()
        {
            if (cboProduto.SelectedItem is not Produto p)
            {
                lblSaldo.Text = "";
                return;
            }
            var qtd = int.TryParse(nudQtd.Text, out var digitada) ? digitada : (int)nudQtd.Value;
            var depois = Entrada ? p.Quantidade + qtd : p.Quantidade - qtd;
            lblSaldo.Text = $"Em estoque agora: {p.Quantidade} {p.Unidade}\nDepois de registrar: {depois} {p.Unidade}";
            lblSaldo.ForeColor = depois < 0 ? Tema.Vermelho : Entrada ? Tema.Verde : Tema.Texto;
        }

        private void Registrar()
        {
            if (cboProduto.SelectedItem is not Produto p) { Erro("Escolha um produto da lista.", cboProduto); return; }
            var tipo = Entrada ? "ENTRADA" : "SAIDA";
            var motivo = ((Opcao)cboMotivo.SelectedItem!).Valor;
            var qtd = (int)nudQtd.Value;

            if (!Entrada && qtd > p.Quantidade) { Erro($"Não dá para tirar {qtd}: só há {p.Quantidade} {p.Unidade} em estoque.", nudQtd); return; }
            if (motivo == "AJUSTE" && string.IsNullOrWhiteSpace(txtObs.Text)) { Erro("No ajuste, explique na observação o que aconteceu.", txtObs); return; }

            try
            {
                _dao.Registrar(p.IdProduto, tipo, qtd, motivo, Validacao.VazioParaNulo(txtObs.Text));
                Sucesso($"{(Entrada ? "Entrada" : "Saída")} de {qtd} {p.Unidade} de {p.Nome} registrada.");
                txtObs.Clear();
                nudQtd.Value = 1;
                CarregarProdutos(p.IdProduto);
                CarregarHistorico();
                cboProduto.Focus();
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        private void Limpar()
        {
            segTipo.Selecionar(0);
            nudQtd.Value = 1;
            txtObs.Clear();
            cboProduto.Focus();
            cboProduto.SelectAll();
        }

        private void CarregarHistorico()
        {
            try
            {
                var tipo = ((Opcao)cboFiltroTipo.SelectedItem!).Valor;
                dgv.DataSource = _dao.Historico(filtroPeriodo.Inicio, filtroPeriodo.Fim, null, tipo.Length == 0 ? null : tipo);
                FormatarData(dgv, "Data");
                AlinharDireita(dgv, "Qtd.");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        protected override bool Atalho(Keys tecla)
        {
            switch (tecla)
            {
                case Keys.Control | Keys.S: Registrar(); return true;
                case Keys.Escape: Limpar(); return true;
                default: return false;
            }
        }
    }
}
