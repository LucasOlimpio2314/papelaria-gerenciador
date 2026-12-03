using System.Drawing.Drawing2D;
using System.Runtime.CompilerServices;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>
    /// Cores, fontes e estilos compartilhados por todas as telas.
    /// Visual minimalista: fundo claro, uma única cor de destaque (azul) e cores de estado (verde/vermelho).
    /// </summary>
    public static class Tema
    {
        // ------------------------------------------------------------------ cores
        public static readonly Color Primaria = Color.FromArgb(37, 99, 235);
        public static readonly Color PrimariaEscura = Color.FromArgb(29, 78, 216);
        public static readonly Color PrimariaClara = Color.FromArgb(239, 246, 255);
        public static readonly Color Texto = Color.FromArgb(17, 24, 39);
        public static readonly Color TextoSecundario = Color.FromArgb(107, 114, 128);
        public static readonly Color Borda = Color.FromArgb(229, 231, 235);
        public static readonly Color Fundo = Color.FromArgb(248, 250, 252);
        public static readonly Color FundoHover = Color.FromArgb(243, 244, 246);
        public static readonly Color Verde = Color.FromArgb(22, 163, 74);
        public static readonly Color VerdeEscuro = Color.FromArgb(21, 128, 61);
        public static readonly Color VerdeClaro = Color.FromArgb(240, 253, 244);
        public static readonly Color Vermelho = Color.FromArgb(220, 38, 38);
        public static readonly Color VermelhoClaro = Color.FromArgb(254, 242, 242);
        public static readonly Color Laranja = Color.FromArgb(217, 119, 6);
        public static readonly Color Escuro = Color.FromArgb(15, 23, 42);

        // nomes antigos (mantidos para as telas que já usavam)
        public static readonly Color Azul = Texto;
        public static readonly Color AzulMedio = Primaria;
        public static readonly Color MenuSelecionado = PrimariaClara;

        // ------------------------------------------------------------------ fontes
        public static readonly Font Fonte = new("Segoe UI", 9.75F);
        public static readonly Font FonteNegrito = new("Segoe UI Semibold", 9.75F);
        public static readonly Font FonteCampo = new("Segoe UI", 10.5F);
        public static readonly Font FonteRotulo = new("Segoe UI", 9F);
        public static readonly Font FontePequena = new("Segoe UI", 8.25F);
        public static readonly Font FonteTitulo = new("Segoe UI Semibold", 17F);
        public static readonly Font FonteSecao = new("Segoe UI Semibold", 12F);
        public static readonly Font FonteIcone = new("Segoe MDL2 Assets", 12F);

        // ------------------------------------------------------------------ grade
        private static readonly ConditionalWeakTable<DataGridView, StrongBox<string>> TextosVazios = new();

        /// <summary>Aplica o visual padrão de listagem a um DataGridView (somente leitura, linha inteira).</summary>
        public static void EstilizarGrade(DataGridView grade)
        {
            grade.ReadOnly = true;
            grade.AllowUserToAddRows = false;
            grade.AllowUserToDeleteRows = false;
            grade.AllowUserToResizeRows = false;
            grade.AllowUserToResizeColumns = true;
            grade.RowHeadersVisible = false;
            grade.MultiSelect = false;
            grade.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            grade.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            grade.BackgroundColor = Color.White;
            grade.BorderStyle = BorderStyle.None;
            grade.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            grade.GridColor = Borda;
            grade.EnableHeadersVisualStyles = false;
            grade.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            grade.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            grade.ColumnHeadersHeight = 40;
            grade.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            grade.ColumnHeadersDefaultCellStyle.ForeColor = TextoSecundario;
            grade.ColumnHeadersDefaultCellStyle.SelectionBackColor = Color.White;
            grade.ColumnHeadersDefaultCellStyle.SelectionForeColor = TextoSecundario;
            grade.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 9F);
            grade.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            grade.DefaultCellStyle.Font = Fonte;
            grade.DefaultCellStyle.ForeColor = Texto;
            grade.DefaultCellStyle.BackColor = Color.White;
            grade.DefaultCellStyle.SelectionBackColor = PrimariaClara;
            grade.DefaultCellStyle.SelectionForeColor = Texto;
            grade.DefaultCellStyle.Padding = new Padding(8, 0, 8, 0);
            grade.AlternatingRowsDefaultCellStyle.BackColor = Color.White;
            grade.RowTemplate.Height = 36;
            grade.StandardTab = true;

            // linha fina abaixo do cabeçalho
            grade.CellPainting += (_, e) =>
            {
                if (e.RowIndex != -1 || e.Graphics == null) return;
                e.Paint(e.CellBounds, DataGridViewPaintParts.All);
                using var caneta = new Pen(Borda);
                e.Graphics.DrawLine(caneta, e.CellBounds.Left, e.CellBounds.Bottom - 1, e.CellBounds.Right, e.CellBounds.Bottom - 1);
                e.Handled = true;
            };

            // destaque da linha sob o mouse
            grade.CellMouseEnter += (_, e) =>
            {
                if (e.RowIndex >= 0 && e.RowIndex < grade.Rows.Count)
                    grade.Rows[e.RowIndex].DefaultCellStyle.BackColor = FundoHover;
            };
            grade.CellMouseLeave += (_, e) =>
            {
                if (e.RowIndex >= 0 && e.RowIndex < grade.Rows.Count)
                    grade.Rows[e.RowIndex].DefaultCellStyle.BackColor = Color.Empty;
            };

            // mensagem quando a lista está vazia
            grade.Paint += (_, e) =>
            {
                if (grade.Rows.Count > 0 || !TextosVazios.TryGetValue(grade, out var texto)) return;
                var area = new Rectangle(24, grade.ColumnHeadersHeight + 28, grade.Width - 48, 60);
                TextRenderer.DrawText(e.Graphics, texto.Value, Fonte, area, TextoSecundario,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.Top | TextFormatFlags.WordBreak);
            };
        }

        /// <summary>Texto exibido no meio da grade quando ela não tem linhas (ex.: "Nenhum cliente encontrado").</summary>
        public static void TextoVazio(DataGridView grade, string texto)
        {
            TextosVazios.AddOrUpdate(grade, new StrongBox<string>(texto));
            grade.Invalidate();
        }

        /// <summary>
        /// Adiciona uma coluna ligada a uma propriedade do objeto exibido na grade
        /// (usar com grade.AutoGenerateColumns = false).
        /// </summary>
        public static DataGridViewTextBoxColumn AdicionarColuna(DataGridView grade, string propriedade, string titulo,
            float peso = 100, string? formato = null, bool alinharDireita = false)
        {
            var coluna = new DataGridViewTextBoxColumn
            {
                Name = propriedade,
                DataPropertyName = propriedade,
                HeaderText = titulo,
                FillWeight = peso,
                SortMode = DataGridViewColumnSortMode.NotSortable,
            };
            if (formato != null)
                coluna.DefaultCellStyle.Format = formato;
            if (alinharDireita)
            {
                coluna.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                coluna.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            grade.Columns.Add(coluna);
            return coluna;
        }

        // ------------------------------------------------------------------ botões
        private static void BotaoBase(Button b, Color fundo, Color texto, Color hover, Color? borda)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.FlatAppearance.BorderSize = borda == null ? 0 : 1;
            if (borda != null) b.FlatAppearance.BorderColor = borda.Value;
            b.FlatAppearance.MouseOverBackColor = hover;
            b.FlatAppearance.MouseDownBackColor = hover;
            b.BackColor = fundo;
            b.ForeColor = texto;
            b.UseVisualStyleBackColor = false;
            b.Font = FonteNegrito;
            b.Cursor = Cursors.Hand;
        }

        /// <summary>Ação principal da área (azul). Use um por área.</summary>
        public static void EstilizarBotaoPrimario(Button b) => BotaoBase(b, Primaria, Color.White, PrimariaEscura, null);

        /// <summary>Ação de conclusão positiva (verde), ex.: Finalizar venda.</summary>
        public static void EstilizarBotaoSucesso(Button b) => BotaoBase(b, Verde, Color.White, VerdeEscuro, null);

        /// <summary>Ação secundária (contorno cinza).</summary>
        public static void EstilizarBotaoSecundario(Button b) => BotaoBase(b, Color.White, Texto, FundoHover, Borda);

        /// <summary>Ação destrutiva (texto vermelho, sem destaque).</summary>
        public static void EstilizarBotaoPerigo(Button b) => BotaoBase(b, Color.White, Vermelho, VermelhoClaro, Borda);

        /// <summary>Botão que parece link (sem borda).</summary>
        public static void EstilizarBotaoLink(Button b, Color? cor = null)
        {
            BotaoBase(b, Color.Transparent, cor ?? Primaria, FundoHover, null);
            b.Font = Fonte;
        }

        // ------------------------------------------------------------------ desenho
        /// <summary>Retângulo de cantos arredondados para pintura personalizada.</summary>
        public static GraphicsPath Arredondado(Rectangle r, int raio)
        {
            var d = raio * 2;
            var p = new GraphicsPath();
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        /// <summary>Desenha uma borda cinza fina em volta do controle (cartões brancos).</summary>
        public static void BordaFina(Control c)
        {
            c.Paint += (_, e) =>
            {
                using var caneta = new Pen(Borda);
                e.Graphics.DrawRectangle(caneta, 0, 0, c.Width - 1, c.Height - 1);
            };
            c.Resize += (_, _) => c.Invalidate();
        }
    }
}
