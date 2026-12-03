using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>
    /// Gráfico de barras simples desenhado com GDI+ (sem bibliotecas externas).
    /// Vertical para séries no tempo (vendas por dia) e horizontal para rankings (por produto, vendedor...).
    /// O mesmo desenho é usado na tela e na imagem enviada para o PDF.
    /// </summary>
    public class GraficoBarras : Control
    {
        private static readonly CultureInfo PtBr = new("pt-BR");
        private List<(string rotulo, decimal valor)> _dados = new();
        private int _realce = -1;
        private RectangleF _plot;   // área das colunas no último desenho na tela (para achar a barra sob o mouse)

        public string Titulo { get; set; } = "";
        public string TextoVazio { get; set; } = "Sem dados para mostrar.";
        /// <summary>true = barras deitadas (ranking); false = colunas (série no tempo).</summary>
        public bool Horizontal { get; set; }
        /// <summary>Valores em reais (true) ou quantidades (false).</summary>
        public bool Moeda { get; set; } = true;
        public Color Cor { get; set; } = Tema.Primaria;
        /// <summary>Máximo de barras no modo horizontal (as demais são somadas em "Outros").</summary>
        public int MaximoBarras { get; set; } = 8;

        public GraficoBarras()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Color.White;
            Font = Tema.Fonte;
        }

        public void Definir(IEnumerable<(string rotulo, decimal valor)> dados)
        {
            _dados = dados.ToList();
            if (Horizontal && _dados.Count > MaximoBarras)
            {
                var ordenados = _dados.OrderByDescending(d => d.valor).ToList();
                _dados = ordenados.Take(MaximoBarras - 1).ToList();
                _dados.Add(("Outros", ordenados.Skip(MaximoBarras - 1).Sum(d => d.valor)));
            }
            _realce = -1;
            Invalidate();
        }

        public bool TemDados => _dados.Count > 0 && _dados.Any(d => d.valor != 0);

        private string Formatar(decimal v) => Moeda ? v.ToString("C2", PtBr) : v.ToString("N0", PtBr);

        /// <summary>Formato curto para o eixo: R$ 1,2 mil.</summary>
        private string Curto(decimal v)
        {
            var prefixo = Moeda ? "R$ " : "";
            return Math.Abs(v) >= 1000
                ? prefixo + (v / 1000).ToString("0.#", PtBr) + " mil"
                : prefixo + v.ToString("0", PtBr);
        }

        /// <summary>Desenha o gráfico em uma imagem (para exportar em PDF).</summary>
        public Bitmap Imagem(int largura, int altura)
        {
            var bmp = new Bitmap(largura * 2, altura * 2);
            using var g = Graphics.FromImage(bmp);
            g.ScaleTransform(2, 2);
            g.Clear(Color.White);
            Desenhar(g, new Rectangle(0, 0, largura, altura), false);
            return bmp;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Desenhar(e.Graphics, ClientRectangle, true);
        }

        private void Desenhar(Graphics g, Rectangle area, bool tela)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            using var fonte = new Font("Segoe UI", 9F);
            using var fontePequena = new Font("Segoe UI", 8F);
            using var fonteTitulo = new Font("Segoe UI Semibold", 11.5F);
            using var pincelTexto = new SolidBrush(Tema.Texto);
            using var pincelSecundario = new SolidBrush(Tema.TextoSecundario);

            var topo = area.Top + 8;
            if (Titulo.Length > 0)
            {
                g.DrawString(Titulo, fonteTitulo, pincelTexto, area.Left + 12, topo);
                topo += 32;
            }
            var corpo = Rectangle.FromLTRB(area.Left + 12, topo, area.Right - 14, area.Bottom - 10);
            if (!TemDados)
            {
                using var formato = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                g.DrawString(TextoVazio, fonte, pincelSecundario, corpo, formato);
                return;
            }
            if (Horizontal) DesenharHorizontal(g, corpo, fonte, pincelTexto, pincelSecundario);
            else DesenharVertical(g, corpo, fonte, fontePequena, pincelTexto, pincelSecundario, tela);
        }

        private void DesenharHorizontal(Graphics g, Rectangle r, Font fonte, Brush texto, Brush secundario)
        {
            var max = Math.Max(_dados.Max(d => d.valor), 0.01m);
            var larguraRotulo = (int)(r.Width * 0.34);
            var larguraValor = (int)g.MeasureString(Formatar(max) + "  ", fonte).Width;
            var larguraBarra = Math.Max(20, r.Width - larguraRotulo - larguraValor - 12);
            var alturaLinha = Math.Min(34f, (float)r.Height / _dados.Count);
            var alturaBarra = Math.Max(6f, alturaLinha * 0.62f);
            using var formatoRotulo = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap, LineAlignment = StringAlignment.Center };
            using var formatoValor = new StringFormat { LineAlignment = StringAlignment.Center };
            using var fundo = new SolidBrush(Tema.Fundo);

            for (var i = 0; i < _dados.Count; i++)
            {
                var (rotulo, valor) = _dados[i];
                var y = r.Top + i * alturaLinha;
                g.DrawString(rotulo, fonte, texto, new RectangleF(r.Left, y, larguraRotulo - 8, alturaLinha), formatoRotulo);
                var xBarra = r.Left + larguraRotulo;
                var yBarra = y + (alturaLinha - alturaBarra) / 2;
                g.FillRectangle(fundo, xBarra, yBarra, larguraBarra, alturaBarra);
                var w = (float)(valor / max) * larguraBarra;
                using var pincel = new SolidBrush(i == _realce ? Tema.PrimariaEscura : (rotulo == "Outros" ? Tema.TextoSecundario : Cor));
                if (w > 0) g.FillRectangle(pincel, xBarra, yBarra, Math.Max(2, w), alturaBarra);
                g.DrawString(Formatar(valor), fonte, secundario, new RectangleF(xBarra + larguraBarra + 8, y, larguraValor + 20, alturaLinha), formatoValor);
            }
        }

        private void DesenharVertical(Graphics g, Rectangle r, Font fonte, Font fontePequena, Brush texto, Brush secundario, bool tela)
        {
            var max = Math.Max(_dados.Max(d => d.valor), 0.01m);
            var passo = PassoEixo(max);
            var topoEixo = Math.Ceiling(max / passo) * passo;

            var larguraEixo = (int)Math.Ceiling(g.MeasureString(Curto(topoEixo), fontePequena).Width) + 14;
            var plot = Rectangle.FromLTRB(r.Left + larguraEixo, r.Top + 16, r.Right, r.Bottom - 22);
            if (tela) _plot = plot;
            using var linha = new Pen(Tema.Borda);
            using var formatoDireita = new StringFormat { Alignment = StringAlignment.Far, LineAlignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip };
            using var formatoCentro = new StringFormat { Alignment = StringAlignment.Center, FormatFlags = StringFormatFlags.NoWrap };

            // linhas de grade e valores do eixo
            for (var v = 0m; v <= topoEixo; v += passo)
            {
                var y = plot.Bottom - (float)(v / topoEixo) * plot.Height;
                g.DrawLine(linha, plot.Left, y, plot.Right, y);
                g.DrawString(Curto(v), fontePequena, secundario, new RectangleF(r.Left, y - 8, larguraEixo - 6, 16), formatoDireita);
            }

            var n = _dados.Count;
            var larguraFatia = (float)plot.Width / n;
            var larguraBarra = Math.Max(3f, Math.Min(46f, larguraFatia * 0.64f));
            // rótulos do eixo X sem encavalar: mostra 1 a cada "pulo"
            var larguraTexto = g.MeasureString(_dados.OrderByDescending(d => d.rotulo.Length).First().rotulo, fontePequena).Width + 6;
            var pulo = Math.Max(1, (int)Math.Ceiling(larguraTexto / larguraFatia));
            var mostrarValores = larguraFatia >= g.MeasureString(Curto(max), fontePequena).Width + 4;

            for (var i = 0; i < n; i++)
            {
                var (rotulo, valor) = _dados[i];
                var xCentro = plot.Left + larguraFatia * i + larguraFatia / 2;
                var h = (float)(valor / topoEixo) * plot.Height;
                using var pincel = new SolidBrush(i == _realce ? Tema.PrimariaEscura : Cor);
                if (h > 0)
                {
                    g.SetClip(new RectangleF(plot.Left, plot.Top - 20, plot.Width, plot.Height + 20));   // corta o arredondado de baixo
                    using (var caminho = Tema.Arredondado(Rectangle.Round(new RectangleF(xCentro - larguraBarra / 2, plot.Bottom - h, larguraBarra, h + 3)), 3))
                        g.FillPath(pincel, caminho);
                    g.ResetClip();
                }
                if (mostrarValores && valor > 0)
                    g.DrawString(Curto(valor), fontePequena, secundario, new RectangleF(xCentro - larguraFatia, plot.Bottom - h - 16, larguraFatia * 2, 16), formatoCentro);
                if (i % pulo == 0)
                    g.DrawString(rotulo, fontePequena, secundario, new RectangleF(xCentro - larguraTexto, plot.Bottom + 4, larguraTexto * 2, 16), formatoCentro);
            }
            using var base_ = new Pen(Tema.TextoSecundario);
            g.DrawLine(base_, plot.Left, plot.Bottom, plot.Right, plot.Bottom);

            // dica com o valor exato da barra sob o mouse
            if (tela && _realce >= 0 && _realce < n)
            {
                var (rotulo, valor) = _dados[_realce];
                var dica = $"{rotulo}: {Formatar(valor)}";
                var tamanho = g.MeasureString(dica, fonte);
                var x = Math.Min(plot.Right - tamanho.Width - 12, Math.Max(plot.Left, plot.Left + larguraFatia * _realce));
                var caixa = new RectangleF(x, plot.Top - 14, tamanho.Width + 12, tamanho.Height + 6);
                using var fundo = new SolidBrush(Tema.Escuro);
                g.FillRectangle(fundo, caixa);
                g.DrawString(dica, fonte, Brushes.White, caixa.X + 6, caixa.Y + 3);
            }
        }

        /// <summary>Passo "redondo" para o eixo (1, 2, 5, 10, 20, 50...), com 4 a 5 linhas.</summary>
        private static decimal PassoEixo(decimal max)
        {
            var bruto = (double)max / 4;
            var potencia = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(bruto, 0.01))));
            var fator = bruto / potencia;
            var passo = fator <= 1 ? 1 : fator <= 2 ? 2 : fator <= 5 ? 5 : 10;
            return (decimal)(passo * potencia);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (Horizontal || _dados.Count == 0) return;
            var largura = _plot.Width / _dados.Count;
            var indice = largura > 0 && e.X >= _plot.Left && e.X <= _plot.Right
                ? Math.Clamp((int)((e.X - _plot.Left) / largura), 0, _dados.Count - 1) : -1;
            if (indice != _realce) { _realce = indice; Invalidate(); }
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            if (_realce != -1) { _realce = -1; Invalidate(); }
        }
    }
}
