using System.Data;
using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>
    /// Relatório de vendas por período: indicadores, detalhamento por produto, vendedor, pagamento e dia,
    /// com gráfico ao lado da tabela. Exporta para PDF e Excel.
    /// </summary>
    public class UcRelatorioVendas : TelaBase
    {
        private readonly VendaDAO _dao = new();
        private readonly FiltroPeriodo filtroPeriodo = new(3);
        private readonly Segmentos segVisao = new(150, 34, 4, "Por produto", "Por vendedor", "Por pagamento", "Por dia");
        private readonly DataGridView dgv = Grade();
        private readonly GraficoBarras grafico = new() { Dock = DockStyle.Fill };
        private readonly DataTable?[] _dados = new DataTable?[4];
        private readonly Label _faturamento, _vendas, _ticket, _descontos, _canceladas;

        public UcRelatorioVendas() : base("Relatório de vendas",
            "Escolha o período: os números atualizam sozinhos. Use os botões abaixo para ver por produto, vendedor, pagamento ou dia.")
        {
            BotoesExportar(() => new Exportacao.DadosExportacao
            {
                Titulo = "Relatório de vendas — " + segVisao.Texto.ToLower(),
                Subtitulo = $"Período: {filtroPeriodo.Inicio:dd/MM/yyyy} a {filtroPeriodo.Fim:dd/MM/yyyy}",
                Indicadores = new()
                {
                    ("Faturamento", _faturamento!.Text), ("Vendas concluídas", _vendas!.Text),
                    ("Valor médio por venda", _ticket!.Text), ("Descontos dados", _descontos!.Text),
                    ("Vendas canceladas", _canceladas!.Text),
                },
                Grade = dgv,
                Grafico = grafico.TemDados ? grafico.Imagem : null,
                NomeArquivo = $"vendas_{segVisao.Texto.ToLower().Replace(' ', '_')}_{filtroPeriodo.Inicio:yyyyMMdd}_{filtroPeriodo.Fim:yyyyMMdd}",
            });

            AdicionarTopo(Linha(filtroPeriodo));

            var cartoes = new FlowLayoutPanel { Height = 108, WrapContents = false, Padding = new Padding(0, 4, 0, 12) };
            (Label valor, Label detalhe) Cartao(string titulo, Color? cor = null)
            {
                var (c, v, d) = Indicador(titulo, cor, 190);
                cartoes.Controls.Add(c);
                return (v, d);
            }
            (_faturamento, _) = Cartao("Faturamento", Tema.Verde);
            (_vendas, _) = Cartao("Vendas concluídas");
            (_ticket, _) = Cartao("Valor médio por venda");
            (_descontos, _) = Cartao("Descontos dados");
            (_canceladas, _) = Cartao("Vendas canceladas");
            AdicionarTopo(cartoes);

            segVisao.Margin = new Padding(0);
            var linhaVisao = new Panel { Height = 48 };
            linhaVisao.Controls.Add(segVisao);
            AdicionarTopo(linhaVisao);
            // tabela à esquerda e gráfico à direita
            var pnlGrafico = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Margin = new Padding(16, 0, 0, 0), Padding = new Padding(4) };
            Tema.BordaFina(pnlGrafico);
            pnlGrafico.Controls.Add(grafico);
            dgv.Margin = new Padding(0);
            var corpo = new TableLayoutPanel { ColumnCount = 2, RowCount = 1 };
            corpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
            corpo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
            corpo.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            corpo.Controls.Add(dgv, 0, 0);
            corpo.Controls.Add(pnlGrafico, 1, 0);
            dgv.Dock = DockStyle.Fill;
            AdicionarCorpo(corpo);
            Tema.TextoVazio(dgv, "Nenhuma venda no período escolhido.");
            Rotulos.TraduzirColunas(dgv, "Forma de pagamento");

            filtroPeriodo.Alterado += (_, _) => Gerar();
            segVisao.Alterado += (_, _) => MostrarVisao();
            Load += (_, _) => Gerar();
        }

        private void Gerar()
        {
            try
            {
                if (filtroPeriodo.Fim < filtroPeriodo.Inicio)
                {
                    Erro("A data final é anterior à inicial.");
                    // não deixa na tela (nem na exportação) os números do período anterior
                    _faturamento.Text = _ticket.Text = _descontos.Text = "—";
                    _vendas.Text = _canceladas.Text = "—";
                    _canceladas.ForeColor = Tema.Texto;
                    for (var i = 0; i < _dados.Length; i++) _dados[i] = null;
                    MostrarVisao();
                    return;
                }
                var (ini, fim) = (filtroPeriodo.Inicio, filtroPeriodo.Fim);
                var r = _dao.Resumo(ini, fim);
                _faturamento.Text = r.faturamento.ToString("C2");
                _vendas.Text = r.vendas.ToString();
                _ticket.Text = r.ticketMedio.ToString("C2");
                _descontos.Text = r.descontos.ToString("C2");
                _canceladas.Text = r.canceladas.ToString();
                _canceladas.ForeColor = r.canceladas > 0 ? Tema.Vermelho : Tema.Texto;

                _dados[0] = _dao.PorProduto(ini, fim);
                _dados[1] = _dao.PorVendedor(ini, fim);
                _dados[2] = _dao.PorPagamento(ini, fim);
                _dados[3] = _dao.PorDia(ini, fim);
                MostrarVisao();
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        private void MostrarVisao()
        {
            // recria as colunas a cada troca, senão a grade reaproveita colunas de mesmo nome fora de ordem
            dgv.DataSource = null;
            dgv.Columns.Clear();
            dgv.DataSource = _dados[segVisao.Selecionado];
            FormatarMoeda(dgv, "Faturamento", "Ticket médio", "Desconto", "Descontos");
            FormatarData(dgv, "Dia", "dd/MM/yyyy (ddd)");
            foreach (DataGridViewColumn c in dgv.Columns)
                if (c.ValueType == typeof(int) || c.ValueType == typeof(long) || c.ValueType == typeof(decimal))
                {
                    c.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    c.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            AtualizarGrafico();
        }

        /// <summary>Gráfico do faturamento da visão escolhida: colunas por dia, barras deitadas nas demais.</summary>
        private void AtualizarGrafico()
        {
            var visao = segVisao.Selecionado;
            grafico.Horizontal = visao != 3;
            grafico.Titulo = "Faturamento " + visao switch
            {
                0 => "por produto",
                1 => "por vendedor",
                2 => "por forma de pagamento",
                _ => "por dia",
            };
            grafico.TextoVazio = "Nenhuma venda no período escolhido.";
            if (_dados[visao] is not DataTable t)
            {
                grafico.Definir(Array.Empty<(string, decimal)>());
                return;
            }
            if (visao == 3)
            {
                // completa os dias sem venda com zero, para o eixo do tempo não enganar
                var porDia = t.Rows.Cast<DataRow>().ToDictionary(r => Convert.ToDateTime(r[0]).Date,
                    r => r["Faturamento"] is DBNull ? 0m : Convert.ToDecimal(r["Faturamento"]));
                var serie = new List<(string, decimal)>();
                for (var d = filtroPeriodo.Inicio.Date; d <= filtroPeriodo.Fim.Date; d = d.AddDays(1))
                    serie.Add((d.ToString("dd/MM"), porDia.GetValueOrDefault(d)));
                grafico.Definir(serie);
                return;
            }
            grafico.Definir(t.Rows.Cast<DataRow>().Select(r =>
            {
                var rotulo = r[0] switch
                {
                    DateTime d => d.ToString("dd/MM"),
                    var v when visao == 2 => Rotulos.Amigavel(v?.ToString()),
                    var v => v?.ToString() ?? "",
                };
                return (rotulo, r["Faturamento"] is DBNull ? 0m : Convert.ToDecimal(r["Faturamento"]));
            }));
        }
    }
}
