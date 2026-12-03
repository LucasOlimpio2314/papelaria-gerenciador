using System.Globalization;
using ClosedXML.Excel;
using papelaria_gerenciador.Dados;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace papelaria_gerenciador.Exportacao
{
    /// <summary>O que uma tela entrega para ser exportado: título, período, indicadores, a grade e (opcional) o gráfico.</summary>
    public sealed class DadosExportacao
    {
        public string Titulo { get; init; } = "";
        public string? Subtitulo { get; init; }
        public List<(string nome, string valor)> Indicadores { get; init; } = new();
        public required DataGridView Grade { get; init; }
        /// <summary>Gera a imagem do gráfico (largura, altura em pixels) ou null se a tela não tem gráfico.</summary>
        public Func<int, int, Bitmap>? Grafico { get; init; }
        /// <summary>Nome sugerido para o arquivo, sem extensão.</summary>
        public string NomeArquivo { get; init; } = "relatorio";
    }

    /// <summary>
    /// Exporta o que está na tela para PDF (QuestPDF) ou para planilha Excel .xlsx (ClosedXML).
    /// As colunas e a ordem são as mesmas da grade; números e datas vão para o Excel como números e datas de verdade.
    /// </summary>
    public static class Exportador
    {
        private static readonly CultureInfo PtBr = new("pt-BR");

        static Exportador() => QuestPDF.Settings.License = LicenseType.Community;

        /// <summary>Pergunta onde salvar e gera o arquivo. Devolve o caminho salvo ou null se o usuário desistiu.</summary>
        public static string? Exportar(IWin32Window dono, DadosExportacao dados, bool pdf)
        {
            if (dados.Grade.Rows.Count == 0)
                throw new InvalidOperationException("Não há dados para exportar. Mude o filtro ou o período.");

            using var dialogo = new SaveFileDialog
            {
                Filter = pdf ? "Documento PDF (*.pdf)|*.pdf" : "Planilha do Excel (*.xlsx)|*.xlsx",
                FileName = dados.NomeArquivo + (pdf ? ".pdf" : ".xlsx"),
                Title = pdf ? "Salvar em PDF" : "Salvar planilha do Excel",
            };
            if (dialogo.ShowDialog(dono) != DialogResult.OK) return null;

            try
            {
                if (pdf) GerarPdf(dados, dialogo.FileName);
                else GerarExcel(dados, dialogo.FileName);
            }
            catch (IOException)
            {
                throw new InvalidOperationException("Não foi possível salvar o arquivo. Se ele estiver aberto em outro programa, feche-o e tente de novo.");
            }
            catch
            {
                // não deixa para trás um arquivo vazio ou pela metade
                try { if (File.Exists(dialogo.FileName) && new FileInfo(dialogo.FileName).Length == 0) File.Delete(dialogo.FileName); } catch { }
                throw;
            }
            return dialogo.FileName;
        }

        // ------------------------------------------------------------------ leitura da grade
        private sealed record Coluna(string Titulo, string? Formato, bool Direita, int Indice);

        private static List<Coluna> Colunas(DataGridView g) => g.Columns.Cast<DataGridViewColumn>()
            .Where(c => c.Visible)
            .OrderBy(c => c.DisplayIndex)
            .Select(c => new Coluna(c.HeaderText, c.DefaultCellStyle.Format,
                c.DefaultCellStyle.Alignment is DataGridViewContentAlignment.MiddleRight, c.Index))
            .ToList();

        private static string Texto(DataGridViewRow linha, Coluna c) =>
            linha.Cells[c.Indice].FormattedValue?.ToString() ?? "";

        private static string Rodape() =>
            $"Gerado em {DateTime.Now:dd/MM/yyyy 'às' HH:mm}" +
            (Sessao.UsuarioLogado is { } u ? $" por {u.Nome}" : "");

        // ------------------------------------------------------------------ PDF
        private static void GerarPdf(DadosExportacao d, string caminho)
        {
            var colunas = Colunas(d.Grade);
            var linhas = d.Grade.Rows.Cast<DataGridViewRow>().Where(l => !l.IsNewRow).ToList();
            var deitado = colunas.Count > 6;
            byte[]? grafico = null;
            if (d.Grafico != null)
            {
                using var bmp = d.Grafico(deitado ? 1000 : 720, 300);
                using var ms = new MemoryStream();
                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                grafico = ms.ToArray();
            }

            var azul = "#2563EB";
            var cinza = "#6B7280";
            var borda = "#E5E7EB";

            Document.Create(doc => doc.Page(pagina =>
            {
                pagina.Size(deitado ? PageSizes.A4.Landscape() : PageSizes.A4);
                pagina.Margin(1.6f, Unit.Centimetre);
                // fonte Lato: vem dentro do pacote QuestPDF, então o PDF sai igual em qualquer computador
                pagina.DefaultTextStyle(t => t.FontSize(9).FontColor("#111827"));

                pagina.Header().PaddingBottom(10).Column(cab =>
                {
                    cab.Item().Row(l =>
                    {
                        l.RelativeItem().Text("Papelaria · Gerenciador").FontSize(9).FontColor(cinza);
                        l.RelativeItem().AlignRight().Text(Rodape()).FontSize(8).FontColor(cinza);
                    });
                    cab.Item().PaddingTop(4).Text(d.Titulo).FontSize(17).SemiBold();
                    if (!string.IsNullOrWhiteSpace(d.Subtitulo))
                        cab.Item().Text(d.Subtitulo).FontSize(10).FontColor(cinza);
                    cab.Item().PaddingTop(6).LineHorizontal(1).LineColor(azul);
                });

                pagina.Content().Column(conteudo =>
                {
                    conteudo.Spacing(12);
                    if (d.Indicadores.Count > 0)
                        conteudo.Item().Row(l =>
                        {
                            l.Spacing(8);
                            foreach (var (nome, valor) in d.Indicadores)
                                l.RelativeItem().Border(1).BorderColor(borda).Padding(8).Column(c =>
                                {
                                    c.Item().Text(nome).FontSize(8).FontColor(cinza);
                                    c.Item().Text(valor).FontSize(13).SemiBold();
                                });
                        });

                    if (grafico != null)
                        conteudo.Item().Border(1).BorderColor(borda).Padding(4).Image(grafico).FitWidth();

                    conteudo.Item().Table(tabela =>
                    {
                        tabela.ColumnsDefinition(def =>
                        {
                            foreach (var c in colunas)
                                def.RelativeColumn(Math.Max(1, (float)d.Grade.Columns[c.Indice].FillWeight / 50));
                        });
                        tabela.Header(h =>
                        {
                            foreach (var c in colunas)
                            {
                                var celula = h.Cell().Background("#F1F5F9").BorderBottom(1).BorderColor(borda).PaddingVertical(5).PaddingHorizontal(4);
                                (c.Direita ? celula.AlignRight() : celula).Text(c.Titulo).SemiBold().FontSize(8.5f);
                            }
                        });
                        for (var i = 0; i < linhas.Count; i++)
                            foreach (var c in colunas)
                            {
                                var celula = tabela.Cell().Background(i % 2 == 1 ? "#F8FAFC" : "#FFFFFF")
                                    .BorderBottom(0.5f).BorderColor(borda).PaddingVertical(4).PaddingHorizontal(4);
                                (c.Direita ? celula.AlignRight() : celula).Text(Texto(linhas[i], c));
                            }
                    });
                    conteudo.Item().Text($"{linhas.Count} registro(s).").FontSize(8).FontColor(cinza);
                });

                pagina.Footer().AlignCenter().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(cinza));
                    t.Span("Página ");
                    t.CurrentPageNumber();
                    t.Span(" de ");
                    t.TotalPages();
                });
            })).GeneratePdf(caminho);
        }

        // ------------------------------------------------------------------ Excel
        private static void GerarExcel(DadosExportacao d, string caminho)
        {
            var colunas = Colunas(d.Grade);
            using var pasta = new XLWorkbook();
            var aba = pasta.Worksheets.Add("Dados");
            aba.Style.Font.FontName = "Segoe UI";
            aba.Style.Font.FontSize = 10;

            var linha = 1;
            aba.Cell(linha, 1).Value = d.Titulo;
            aba.Cell(linha, 1).Style.Font.SetBold().Font.SetFontSize(15);
            linha++;
            if (!string.IsNullOrWhiteSpace(d.Subtitulo))
                aba.Cell(linha++, 1).Value = d.Subtitulo;
            aba.Cell(linha, 1).Value = Rodape();
            aba.Cell(linha, 1).Style.Font.FontColor = XLColor.Gray;
            linha += 2;

            foreach (var (nome, valor) in d.Indicadores)
            {
                aba.Cell(linha, 1).Value = nome;
                aba.Cell(linha, 1).Style.Font.FontColor = XLColor.Gray;
                Indicador(aba.Cell(linha, 2), valor);
                aba.Cell(linha, 2).Style.Font.SetBold();
                linha++;
            }
            if (d.Indicadores.Count > 0) linha++;

            var inicioTabela = linha;
            for (var i = 0; i < colunas.Count; i++)
                aba.Cell(linha, i + 1).Value = colunas[i].Titulo;
            foreach (DataGridViewRow l in d.Grade.Rows)
            {
                if (l.IsNewRow) continue;
                linha++;
                for (var i = 0; i < colunas.Count; i++)
                    Preencher(aba.Cell(linha, i + 1), l, colunas[i]);
            }

            var tabela = aba.Range(inicioTabela, 1, linha, colunas.Count).CreateTable("Tabela");
            tabela.Theme = XLTableTheme.TableStyleLight9;
            tabela.ShowAutoFilter = true;
            aba.SheetView.FreezeRows(inicioTabela);
            aba.Columns(1, colunas.Count).AdjustToContents(inicioTabela, linha, 8, 60);

            if (d.Grafico != null)
            {
                var abaGrafico = pasta.Worksheets.Add("Gráfico");
                using var bmp = d.Grafico(900, 320);
                using var ms = new MemoryStream();
                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                ms.Position = 0;
                abaGrafico.AddPicture(ms).MoveTo(abaGrafico.Cell(2, 2)).WithSize(900, 320);
            }
            pasta.SaveAs(caminho);
        }

        /// <summary>Indicadores como "R$ 912,27" ou "12" vão como número (o Excel consegue somar); o resto vai como texto.</summary>
        private static void Indicador(IXLCell celula, string valor)
        {
            if (valor.Contains("R$") && decimal.TryParse(valor, NumberStyles.Currency, PtBr, out var reais))
            {
                celula.Value = (double)reais;
                celula.Style.NumberFormat.Format = "\"R$\" #,##0.00";
            }
            else if (int.TryParse(valor, NumberStyles.Integer | NumberStyles.AllowThousands, PtBr, out var inteiro))
            {
                celula.Value = inteiro;
                celula.Style.NumberFormat.Format = "#,##0";
            }
            else celula.Value = valor;
            celula.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
        }

        /// <summary>Números e datas vão como números/datas (o Excel soma e ordena); o resto vai como o texto da tela.</summary>
        private static void Preencher(IXLCell celula, DataGridViewRow linha, Coluna c)
        {
            var valor = linha.Cells[c.Indice].Value;
            var formato = c.Formato ?? "";
            switch (valor)
            {
                case decimal or double or float when !formato.Contains('%'):
                    var numero = Convert.ToDouble(valor);
                    celula.Value = numero;
                    // SUM() do MySQL devolve DECIMAL até para quantidades: sem formato na tela e sem casas = inteiro
                    celula.Style.NumberFormat.Format = formato.StartsWith("C") ? "\"R$\" #,##0.00"
                        : formato.Length == 0 && numero == Math.Truncate(numero) ? "#,##0" : "#,##0.00";
                    break;
                case int or long or short or byte or uint or ulong when !formato.Contains('%'):
                    celula.Value = Convert.ToDouble(valor);
                    celula.Style.NumberFormat.Format = "#,##0";
                    break;
                case DateTime data:
                    celula.Value = data;
                    celula.Style.DateFormat.Format = formato.Contains("HH") || data.TimeOfDay != TimeSpan.Zero
                        ? "dd/mm/yyyy hh:mm" : "dd/mm/yyyy";
                    break;
                default:
                    celula.Value = Texto(linha, c);
                    break;
            }
        }
    }
}
