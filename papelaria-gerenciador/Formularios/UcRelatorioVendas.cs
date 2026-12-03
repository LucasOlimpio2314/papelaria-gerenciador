using System.Data;
using System.Text;
using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>Relatório de vendas por período: indicadores e detalhamento por produto, vendedor, pagamento e dia. Exporta CSV.</summary>
    public class UcRelatorioVendas : TelaBase
    {
        private readonly VendaDAO _dao = new();
        private readonly FiltroPeriodo filtroPeriodo = new(3);
        private readonly Segmentos segVisao = new(150, 34, 4, "Por produto", "Por vendedor", "Por pagamento", "Por dia");
        private readonly DataGridView dgv = Grade();
        private readonly DataTable?[] _dados = new DataTable?[4];
        private readonly Label _faturamento, _vendas, _ticket, _descontos, _canceladas;

        public UcRelatorioVendas() : base("Relatório de vendas",
            "Escolha o período: os números atualizam sozinhos. Use os botões abaixo para ver por produto, vendedor, pagamento ou dia.")
        {
            var exportar = new Button { Text = "Exportar para Excel", Width = 180 };
            Tema.EstilizarBotaoSecundario(exportar);
            exportar.Click += (_, _) => ExportarCsv();
            AcaoTopo(exportar);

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
            AdicionarCorpo(dgv);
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
        }

        private void ExportarCsv()
        {
            if (_dados[segVisao.Selecionado] is not DataTable dados || dados.Rows.Count == 0)
            {
                Erro("Não há dados para exportar no período escolhido.");
                return;
            }

            using var dialogo = new SaveFileDialog
            {
                Filter = "Planilha CSV (*.csv)|*.csv",
                FileName = $"vendas_{segVisao.Texto.ToLower().Replace(' ', '_')}_{filtroPeriodo.Inicio:yyyyMMdd}_{filtroPeriodo.Fim:yyyyMMdd}.csv",
            };
            if (dialogo.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                var sb = new StringBuilder();
                sb.AppendLine(string.Join(";", dados.Columns.Cast<DataColumn>().Select(c => c.ColumnName)));
                foreach (DataRow linha in dados.Rows)
                    sb.AppendLine(string.Join(";", linha.ItemArray.Select(v => v switch
                    {
                        DateTime d => d.ToString("dd/MM/yyyy"),
                        decimal m => m.ToString("0.00"),
                        _ => (v?.ToString() ?? "").Replace(";", ","),
                    })));
                File.WriteAllText(dialogo.FileName, sb.ToString(), new UTF8Encoding(true)); // BOM: Excel abre acentos certo
                Sucesso("Arquivo salvo: " + Path.GetFileName(dialogo.FileName));
            }
            catch (Exception ex) { Erro(ex.Message); }
        }
    }
}
