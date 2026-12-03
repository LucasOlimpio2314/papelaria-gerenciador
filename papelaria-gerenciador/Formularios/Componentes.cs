using System.Drawing.Drawing2D;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>Opção de lista com valor gravado no banco e texto amigável para o usuário.</summary>
    public sealed record Opcao(string Valor, string Texto)
    {
        public override string ToString() => Texto;
    }

    /// <summary>Troca os códigos gravados no banco (CREDITO, CONCLUIDA...) por texto normal nas telas.</summary>
    public static class Rotulos
    {
        public static string Amigavel(string? codigo) => codigo switch
        {
            "DINHEIRO" => "Dinheiro",
            "DEBITO" => "Débito",
            "CREDITO" => "Crédito",
            "PIX" => "PIX",
            "CONCLUIDA" => "Concluída",
            "CANCELADA" => "Cancelada",
            "VENDA" => "Venda",
            "COMPRA" => "Compra",
            "PERDA" => "Perda",
            "AJUSTE" => "Ajuste",
            "DEVOLUCAO" => "Devolução",
            "ENTRADA" => "Entrada",
            "SAIDA" => "Saída",
            _ => codigo ?? "",
        };

        /// <summary>Mostra as colunas informadas com o texto amigável (o valor gravado não muda).</summary>
        public static void TraduzirColunas(DataGridView grade, params string[] colunas)
        {
            var nomes = colunas.ToHashSet();
            grade.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || e.Value is not string codigo || !nomes.Contains(grade.Columns[e.ColumnIndex].Name)) return;
                e.Value = Amigavel(codigo);
                e.FormattingApplied = true;
                if (codigo == "CANCELADA") e.CellStyle!.ForeColor = Tema.Vermelho;
            };
        }
    }

    /// <summary>Aviso flutuante (toast) na parte de baixo da tela. Sucesso some em 4 s, erro em 8 s; clique fecha.</summary>
    internal sealed class Aviso : Label
    {
        private readonly System.Windows.Forms.Timer _timer = new();
        private bool _erro;

        public Aviso()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint, true);
            AutoSize = false;
            Visible = false;
            Font = Tema.FonteNegrito;
            Cursor = Cursors.Hand;
            Name = "lblMensagem";
            _timer.Tick += (_, _) => Esconder();
            Click += (_, _) => Esconder();
        }

        public void Mostrar(string texto, bool erro)
        {
            if (Parent == null) return;
            Text = texto;
            _erro = erro;
            var maximo = Math.Max(240, Math.Min(680, Parent.ClientSize.Width - 80));
            var medida = TextRenderer.MeasureText(texto, Font, new Size(maximo - 64, 0), TextFormatFlags.WordBreak);
            Size = new Size(Math.Min(maximo, medida.Width + 64), Math.Max(44, medida.Height + 24));
            Posicionar();
            Visible = true;
            BringToFront();
            Invalidate();
            _timer.Stop();
            _timer.Interval = erro ? 8000 : 4000;
            _timer.Start();
        }

        public void Esconder()
        {
            _timer.Stop();
            Visible = false;
        }

        public void Posicionar()
        {
            if (Parent == null) return;
            Left = (Parent.ClientSize.Width - Width) / 2;
            Top = Parent.ClientSize.Height - Height - 24;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(_erro ? Tema.Vermelho : Tema.Escuro);
            var icone = _erro ? "" : ""; // Error / CheckMark
            TextRenderer.DrawText(e.Graphics, icone, Tema.FonteIcone, new Rectangle(16, 0, 24, Height),
                _erro ? Color.White : Color.FromArgb(74, 222, 128), TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(48, 0, Width - 64, Height), Color.White,
                TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak | TextFormatFlags.Left);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer.Dispose();
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Painel branco de edição à direita das telas de cadastro:
    /// título, frase de ajuda, campos (com rolagem) e rodapé fixo com Salvar/Cancelar.
    /// </summary>
    public sealed class PainelEdicao : Panel
    {
        /// <summary>Largura de um campo que ocupa a linha inteira / meia linha.</summary>
        public const int Inteira = 344, Meia = 166;

        public readonly Label Titulo;
        public readonly Label Dica;
        public readonly FlowLayoutPanel Campos;
        public readonly FlowLayoutPanel Rodape;
        private readonly Panel _rodape;

        public PainelEdicao(string titulo)
        {
            Width = 420;
            BackColor = Color.White;
            Padding = new Padding(24, 20, 20, 0);
            Tema.BordaFina(this);

            Titulo = new Label { Text = titulo, Dock = DockStyle.Top, Height = 30, Font = Tema.FonteSecao, ForeColor = Tema.Texto };
            Dica = new Label { Dock = DockStyle.Top, Height = 44, ForeColor = Tema.TextoSecundario };
            Campos = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
                AutoScroll = true, Padding = new Padding(0, 2, 0, 8),
            };

            _rodape = new Panel { Dock = DockStyle.Bottom, Height = 92 };
            _rodape.Paint += (_, e) =>
            {
                using var caneta = new Pen(Tema.Borda);
                e.Graphics.DrawLine(caneta, 0, 0, _rodape.Width, 0);
            };
            Rodape = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 62, Padding = new Padding(0, 14, 0, 0), WrapContents = false };
            var atalhos = new Label
            {
                Dock = DockStyle.Fill, ForeColor = Tema.TextoSecundario, Font = Tema.FontePequena,
                Text = "Enter próximo campo  ·  Ctrl+S salvar  ·  Esc cancelar",
            };
            _rodape.Controls.Add(atalhos);
            _rodape.Controls.Add(Rodape);

            Controls.Add(Campos);
            Controls.Add(_rodape);
            Controls.Add(Dica);
            Controls.Add(Titulo);
        }

        public void Adicionar(params Control[] controles) => Campos.Controls.AddRange(controles);

        /// <summary>Coloca os botões Salvar (azul) e Cancelar no rodapé.</summary>
        public void Botoes(Button salvar, Button cancelar)
        {
            foreach (var b in new[] { salvar, cancelar })
            {
                b.Size = new Size(Meia, 38);
                b.Margin = new Padding(0, 0, 12, 0);
                Rodape.Controls.Add(b);
            }
            Tema.EstilizarBotaoPrimario(salvar);
            Tema.EstilizarBotaoSecundario(cancelar);
        }

        /// <summary>Esconde o rodapé e bloqueia os campos (tela somente para consulta).</summary>
        public bool SomenteLeitura
        {
            get => !_rodape.Visible;
            set
            {
                _rodape.Visible = !value;
                foreach (var c in Entradas(Campos)) c.Enabled = !value;
            }
        }

        private static bool EhEntrada(Control c) => c is TextBoxBase or ComboBox or NumericUpDown or DateTimePicker;

        /// <summary>Campos de digitação na ordem do Tab.</summary>
        private static IEnumerable<Control> Entradas(Control raiz) =>
            raiz.Controls.Cast<Control>().OrderBy(c => c.TabIndex)
                .SelectMany(c => EhEntrada(c) ? new[] { c } : Entradas(c));

        /// <summary>Coloca o cursor no primeiro campo do formulário.</summary>
        public void FocarPrimeiro()
        {
            var primeiro = Entradas(Campos).FirstOrDefault(c => c.Visible && c.Enabled);
            primeiro?.Focus();
            if (primeiro is TextBoxBase t) t.SelectAll();
        }

        /// <summary>Enter num campo: vai para o próximo; no último, vai para o botão Salvar.</summary>
        public bool AvancarCampo(Control atual)
        {
            var lista = Entradas(Campos).Where(c => c.Visible && c.Enabled).ToList();
            var i = lista.IndexOf(atual);
            if (i < 0) return false;
            if (i + 1 < lista.Count)
            {
                lista[i + 1].Focus();
                if (lista[i + 1] is TextBoxBase t) t.SelectAll();
            }
            else if (Rodape.Controls.Count > 0)
                Rodape.Controls[0].Focus();
            return true;
        }

        /// <summary>Texto informativo de uma linha dentro do formulário (ex.: "Cliente desde ...").</summary>
        public static Label Info() => new()
        {
            AutoSize = false, Width = Inteira, Height = 24, ForeColor = Tema.TextoSecundario,
            Margin = new Padding(0, 0, 0, 6), TextAlign = ContentAlignment.MiddleLeft,
        };

        /// <summary>Botão discreto para ações destrutivas (inativar/excluir), no fim do formulário.</summary>
        public static Button AcaoPerigo(string texto, EventHandler clique)
        {
            var b = new Button { Text = texto, Size = new Size(Inteira, 34), Margin = new Padding(0, 12, 0, 0) };
            Tema.EstilizarBotaoPerigo(b);
            b.Click += clique;
            return b;
        }
    }

    /// <summary>Grupo de botões em que só um fica selecionado (ex.: forma de pagamento, Entrada/Saída).</summary>
    public sealed class Segmentos : FlowLayoutPanel
    {
        private readonly List<Button> _botoes = new();
        public int Selecionado { get; private set; } = -1;
        public event EventHandler? Alterado;

        public Segmentos(int larguraBotao, int alturaBotao, int porLinha, params string[] opcoes)
        {
            WrapContents = porLinha < opcoes.Length;
            AutoSize = !WrapContents;
            Margin = new Padding(0, 0, 0, 8);
            Padding = new Padding(0);
            if (WrapContents)
                Size = new Size(porLinha * (larguraBotao + 8), (int)Math.Ceiling(opcoes.Length / (double)porLinha) * (alturaBotao + 8));

            for (var i = 0; i < opcoes.Length; i++)
            {
                var indice = i;
                var b = new Button { Text = opcoes[i], Size = new Size(larguraBotao, alturaBotao), Margin = new Padding(0, 0, 8, 8) };
                b.Click += (_, _) => Selecionar(indice);
                _botoes.Add(b);
                Controls.Add(b);
            }
            Selecionar(0, false);
        }

        public string Texto => _botoes[Selecionado].Text;

        public void Selecionar(int indice, bool avisar = true)
        {
            Selecionado = indice;
            for (var i = 0; i < _botoes.Count; i++)
            {
                if (i == indice) Tema.EstilizarBotaoPrimario(_botoes[i]);
                else Tema.EstilizarBotaoSecundario(_botoes[i]);
            }
            if (avisar) Alterado?.Invoke(this, EventArgs.Empty);
        }
    }

    /// <summary>Filtro de período com atalhos (Hoje, 7 dias, Este mês...) e datas De/Até.</summary>
    public sealed class FiltroPeriodo : FlowLayoutPanel
    {
        private const int Personalizado = 5;
        public readonly ComboBox Periodo = TelaBase.Lista("Hoje", "Últimos 7 dias", "Últimos 30 dias", "Este mês", "Mês passado", "Personalizado");
        public readonly DateTimePicker De = TelaBase.Data(DateTime.Today);
        public readonly DateTimePicker Ate = TelaBase.Data(DateTime.Today);
        public event EventHandler? Alterado;
        private bool _ajustando;

        public FiltroPeriodo(int padrao)
        {
            AutoSize = true;
            WrapContents = false;
            Margin = new Padding(0);
            Controls.Add(TelaBase.Campo("Período", Periodo, 150));
            Controls.Add(TelaBase.Campo("De", De, 118));
            Controls.Add(TelaBase.Campo("Até", Ate, 118));

            Periodo.SelectedIndex = padrao;
            AplicarAtalho();
            Periodo.SelectedIndexChanged += (_, _) =>
            {
                if (_ajustando) return;
                AplicarAtalho();
                Alterado?.Invoke(this, EventArgs.Empty);
            };
            De.ValueChanged += DataManual;
            Ate.ValueChanged += DataManual;
        }

        public DateTime Inicio => De.Value.Date;
        public DateTime Fim => Ate.Value.Date;

        private void DataManual(object? sender, EventArgs e)
        {
            if (_ajustando) return;
            _ajustando = true;
            Periodo.SelectedIndex = Personalizado;
            _ajustando = false;
            Alterado?.Invoke(this, EventArgs.Empty);
        }

        private void AplicarAtalho()
        {
            var hoje = DateTime.Today;
            var inicioMes = new DateTime(hoje.Year, hoje.Month, 1);
            (DateTime de, DateTime ate)? faixa = Periodo.SelectedIndex switch
            {
                0 => (hoje, hoje),
                1 => (hoje.AddDays(-6), hoje),
                2 => (hoje.AddDays(-29), hoje),
                3 => (inicioMes, hoje),
                4 => (inicioMes.AddMonths(-1), inicioMes.AddDays(-1)),
                _ => null,
            };
            if (faixa == null) return;
            _ajustando = true;
            De.Value = faixa.Value.de;
            Ate.Value = faixa.Value.ate;
            _ajustando = false;
        }
    }

    /// <summary>Caixas de diálogo simples no visual do sistema.</summary>
    public static class Dialogo
    {
        /// <summary>Pede um texto obrigatório (ex.: motivo do cancelamento). Devolve null se o usuário desistir.</summary>
        public static string? PedirTexto(IWin32Window dono, string titulo, string mensagem, string textoConfirmar)
        {
            using var form = new Form
            {
                Text = titulo,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterParent,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                ClientSize = new Size(460, 214),
                BackColor = Color.White,
                Font = Tema.Fonte,
            };
            var lbl = new Label { Text = mensagem, Location = new Point(24, 20), Size = new Size(412, 58), ForeColor = Tema.Texto };
            var txt = new TextBox { Location = new Point(24, 84), Width = 412, Font = Tema.FonteCampo, MaxLength = 255, Name = "txtResposta" };
            var erro = new Label { Location = new Point(24, 116), Size = new Size(412, 20), ForeColor = Tema.Vermelho };
            var voltar = new Button { Text = "Voltar", Size = new Size(120, 38), Location = new Point(166, 154), DialogResult = DialogResult.Cancel };
            var confirmar = new Button { Text = textoConfirmar, Size = new Size(150, 38), Location = new Point(286, 154) };
            Tema.EstilizarBotaoSecundario(voltar);
            Tema.EstilizarBotaoPrimario(confirmar);
            confirmar.Click += (_, _) =>
            {
                if (txt.Text.Trim().Length < 5)
                {
                    erro.Text = "Escreva pelo menos 5 letras para continuar.";
                    txt.Focus();
                    return;
                }
                form.DialogResult = DialogResult.OK;
            };
            form.Controls.AddRange(new Control[] { lbl, txt, erro, voltar, confirmar });
            form.AcceptButton = confirmar;
            form.CancelButton = voltar;
            return form.ShowDialog(dono) == DialogResult.OK ? txt.Text.Trim() : null;
        }
    }

    /// <summary>Item do menu lateral: ícone, texto e atalho de teclado, com destaque quando selecionado.</summary>
    public sealed class BotaoMenu : Button
    {
        private bool _hover;
        private bool _ativo;

        public BotaoMenu(string icone, string texto, string? atalho)
        {
            Icone = icone;
            Text = texto;
            Atalho = atalho;
            Height = 40;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            Cursor = Cursors.Hand;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
        }

        public string Icone { get; }
        public string? Atalho { get; }

        public bool Ativo
        {
            get => _ativo;
            set { _ativo = value; Invalidate(); }
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var fundo = _ativo ? Tema.PrimariaClara : _hover ? Tema.FundoHover : Color.Empty;
            if (fundo != Color.Empty)
            {
                using var caminho = Tema.Arredondado(new Rectangle(10, 2, Width - 20, Height - 4), 6);
                using var pincel = new SolidBrush(fundo);
                g.FillPath(pincel, caminho);
            }
            var cor = _ativo ? Tema.Primaria : Tema.Texto;
            TextRenderer.DrawText(g, Icone, Tema.FonteIcone, new Rectangle(22, 0, 24, Height), _ativo ? Tema.Primaria : Tema.TextoSecundario,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, Text, _ativo ? Tema.FonteNegrito : Tema.Fonte, new Rectangle(56, 0, Width - 100, Height), cor,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis);
            if (Atalho != null)
                TextRenderer.DrawText(g, Atalho, Tema.FontePequena, new Rectangle(Width - 64, 0, 44, Height), Tema.TextoSecundario,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.Right);
            if (Focused && ShowFocusCues)
            {
                using var caneta = new Pen(Tema.Primaria) { DashStyle = DashStyle.Dot };
                g.DrawRectangle(caneta, 12, 4, Width - 25, Height - 9);
            }
        }
    }
}
