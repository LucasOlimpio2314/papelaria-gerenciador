namespace papelaria_gerenciador.Formularios
{
    /// <summary>
    /// Base de todas as telas do sistema. Padrão visual:
    ///  - cabeçalho com título, uma frase dizendo o que fazer na tela e as ações principais à direita;
    ///  - blocos empilhados (AdicionarTopo) e um corpo que ocupa o resto (AdicionarCorpo);
    ///  - avisos de sucesso/erro flutuantes na parte de baixo (somem sozinhos);
    ///  - atalhos de teclado por tela (método Atalho).
    /// </summary>
    public class TelaBase : UserControl
    {
        protected readonly Label LblTitulo;
        protected readonly Label LblDica;
        private readonly FlowLayoutPanel _acoes;
        private readonly Aviso _aviso = new();

        public TelaBase(string titulo, string dica = "")
        {
            BackColor = Tema.Fundo;
            Font = Tema.Fonte;
            ForeColor = Tema.Texto;
            Padding = new Padding(28, 20, 28, 24);
            DoubleBuffered = true;

            var cabecalho = new Panel { Height = 78 };
            LblTitulo = new Label
            {
                Text = titulo,
                AutoSize = true,
                Location = new Point(-3, 0),
                Font = Tema.FonteTitulo,
                ForeColor = Tema.Texto,
            };
            LblDica = new Label
            {
                Text = dica,
                AutoSize = true,
                Location = new Point(0, 40),
                ForeColor = Tema.TextoSecundario,
            };
            _acoes = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                AutoSize = true,
                Padding = new Padding(0, 4, 0, 0),
            };
            cabecalho.Controls.Add(_acoes);
            cabecalho.Controls.Add(LblTitulo);
            cabecalho.Controls.Add(LblDica);
            AdicionarTopo(cabecalho);

            Controls.Add(_aviso);
            Resize += (_, _) => _aviso.Posicionar();
        }

        /// <summary>Dá a cada controle declarado como campo o nome do campo (ex.: txtBusca), como faz o designer.</summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            foreach (var campo in GetType().GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic))
                if (campo.GetValue(this) is Control c && string.IsNullOrEmpty(c.Name))
                    c.Name = campo.Name;
            base.OnHandleCreated(e);
        }

        // ------------------------------------------------------------------ montagem
        /// <summary>Botões no canto direito do cabeçalho (o primeiro fica mais à direita).</summary>
        protected void AcaoTopo(params Control[] controles)
        {
            foreach (var c in controles)
            {
                c.Margin = new Padding(8, 0, 0, 0);
                if (c is Button b) b.Height = 36;
                _acoes.Controls.Add(c);
            }
        }

        /// <summary>Empilha um bloco no topo (abaixo dos já adicionados).</summary>
        protected void AdicionarTopo(Control bloco)
        {
            bloco.Dock = DockStyle.Top;
            Controls.Add(bloco);
            bloco.BringToFront();
        }

        /// <summary>Painel fixo à direita (ex.: formulário de edição), com um espaço separando do corpo.</summary>
        protected void AdicionarLateral(Control painel)
        {
            painel.Dock = DockStyle.Right;
            Controls.Add(painel);
            painel.BringToFront();
            var espaco = new Panel { Dock = DockStyle.Right, Width = 16 };
            Controls.Add(espaco);
            espaco.BringToFront();
        }

        /// <summary>Bloco que ocupa o espaço restante (chamar por último).</summary>
        protected void AdicionarCorpo(Control bloco)
        {
            bloco.Dock = DockStyle.Fill;
            Controls.Add(bloco);
            bloco.BringToFront();
        }

        /// <summary>Espaço vertical entre blocos.</summary>
        protected void Espaco(int altura = 12) => AdicionarTopo(new Panel { Height = altura });

        // ------------------------------------------------------------------ avisos
        protected void Sucesso(string texto) => _aviso.Mostrar(texto, false);

        /// <summary>Mostra o erro e, se informado, leva o cursor para o campo com problema.</summary>
        protected void Erro(string texto, Control? campo = null)
        {
            _aviso.Mostrar(texto, true);
            campo?.Focus();
        }

        protected void LimparAviso() => _aviso.Esconder();

        // ------------------------------------------------------------------ exportação
        /// <summary>Coloca os botões "Exportar PDF" e "Exportar Excel" no cabeçalho da tela.</summary>
        protected void BotoesExportar(Func<Exportacao.DadosExportacao> dados)
        {
            var excel = Botao("Exportar Excel", false, (_, _) => Exportar(dados, false), 140);
            var pdf = Botao("Exportar PDF", false, (_, _) => Exportar(dados, true), 130);
            AcaoTopo(excel, pdf);
        }

        private void Exportar(Func<Exportacao.DadosExportacao> dados, bool pdf)
        {
            try
            {
                Cursor = Cursors.WaitCursor;
                var caminho = Exportacao.Exportador.Exportar(FindForm()!, dados(), pdf);
                if (caminho != null) Sucesso("Arquivo salvo: " + Path.GetFileName(caminho));
            }
            catch (Exception ex) { Erro(Dados.Validacao.MensagemErro(ex)); }
            finally { Cursor = Cursors.Default; }
        }

        // ------------------------------------------------------------------ teclado
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // Enter dentro de um formulário de edição pula para o próximo campo
            if (keyData == Keys.Enter && ActiveControl is { } ativo && ativo is not Button
                && !(ativo is ComboBox { DroppedDown: true }))
            {
                for (var p = ativo.Parent; p != null && p != this; p = p.Parent)
                    if (p is PainelEdicao painel)
                    {
                        if (painel.AvancarCampo(ativo)) return true;
                        break;
                    }
            }
            return Atalho(keyData) || base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>Atalhos de teclado da tela. Devolve true se a tecla foi tratada.</summary>
        protected virtual bool Atalho(Keys tecla) => false;

        /// <summary>Chamado antes de trocar de tela. Devolve false para impedir (ex.: venda em andamento).</summary>
        public virtual bool PodeSair() => true;

        /// <summary>Seta ↓ na caixa de pesquisa leva para a lista; Esc limpa a pesquisa.</summary>
        protected static void LigarBuscaALista(TextBox busca, DataGridView lista)
        {
            busca.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Down && lista.Rows.Count > 0)
                {
                    e.Handled = true;
                    lista.Focus();
                    lista.CurrentCell = lista.Rows[0].Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                }
            };
        }

        // ------------------------------------------------------------------ fábricas de controles
        /// <summary>Rótulo em cima, controle embaixo, com a largura informada.</summary>
        public static Panel Campo(string rotulo, Control controle, int largura = 200)
        {
            var painel = new Panel { Width = largura, Height = 56, Margin = new Padding(0, 0, 12, 8) };
            painel.Controls.Add(new Label
            {
                Text = rotulo,
                AutoSize = true,
                Location = new Point(-2, 0),
                ForeColor = Tema.TextoSecundario,
                Font = Tema.FonteRotulo,
            });
            controle.Location = new Point(0, 20);
            controle.Width = largura;
            if (controle is TextBox or ComboBox or NumericUpDown or DateTimePicker or MaskedTextBox)
                controle.Font = Tema.FonteCampo;
            painel.Controls.Add(controle);
            return painel;
        }

        /// <summary>Linha de controles lado a lado.</summary>
        public static FlowLayoutPanel Linha(params Control[] controles)
        {
            var linha = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0), Padding = new Padding(0) };
            linha.Controls.AddRange(controles);
            return linha;
        }

        /// <summary>Botão alinhado com os campos de uma linha (primário = azul).</summary>
        public static Button Botao(string texto, bool primario, EventHandler clique, int largura = 140)
        {
            var b = new Button { Text = texto, Size = new Size(largura, 32), Margin = new Padding(0, 19, 12, 8) };
            if (primario) Tema.EstilizarBotaoPrimario(b);
            else Tema.EstilizarBotaoSecundario(b);
            b.Click += clique;
            return b;
        }

        /// <summary>Caixa de seleção alinhada com os campos de uma linha de filtros.</summary>
        public static CheckBox Opcao(string texto) => new()
        {
            Text = texto,
            AutoSize = true,
            Margin = new Padding(4, 26, 16, 0),
            ForeColor = Tema.Texto,
            Cursor = Cursors.Hand,
        };

        public static TextBox CaixaBusca(string placeholder) => new() { PlaceholderText = placeholder };

        public static DataGridView Grade()
        {
            var g = new DataGridView { AutoGenerateColumns = true };
            Tema.EstilizarGrade(g);
            return g;
        }

        public static ComboBox Lista(params object[] itens)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
            c.Items.AddRange(itens);
            if (c.Items.Count > 0) c.SelectedIndex = 0;
            return c;
        }

        public static DateTimePicker Data(DateTime valor) =>
            new() { Format = DateTimePickerFormat.Short, Value = valor };

        public static NumericUpDown Numero(decimal min, decimal max, int casas = 0, decimal valor = 0) =>
            new()
            {
                Minimum = min, Maximum = max, DecimalPlaces = casas, Value = valor,
                ThousandsSeparator = casas > 0, TextAlign = HorizontalAlignment.Right,
            };

        /// <summary>Título de seção dentro da tela.</summary>
        public static Label Secao(string texto) => new()
        {
            Text = texto,
            Height = 32,
            Font = Tema.FonteSecao,
            ForeColor = Tema.Texto,
            TextAlign = ContentAlignment.MiddleLeft,
        };

        /// <summary>Cartão de indicador (título, valor grande e detalhe).</summary>
        public static (Panel cartao, Label valor, Label detalhe) Indicador(string titulo, Color? corValor = null, int largura = 210)
        {
            var cartao = new Panel { Size = new Size(largura, 92), Margin = new Padding(0, 0, 12, 0), BackColor = Color.White };
            Tema.BordaFina(cartao);
            var lblValor = new Label
            {
                Text = "—", AutoSize = true, Location = new Point(14, 32),
                Font = new Font("Segoe UI Semibold", 17F), ForeColor = corValor ?? Tema.Texto,
            };
            var lblDetalhe = new Label
            {
                Text = "", AutoSize = true, Location = new Point(16, 66),
                ForeColor = Tema.TextoSecundario, Font = Tema.FonteRotulo,
            };
            cartao.Controls.Add(new Label
            {
                Text = titulo, AutoSize = true, Location = new Point(16, 12),
                ForeColor = Tema.TextoSecundario, Font = Tema.FonteRotulo,
            });
            cartao.Controls.Add(lblValor);
            cartao.Controls.Add(lblDetalhe);
            return (cartao, lblValor, lblDetalhe);
        }

        /// <summary>Formata colunas de uma grade preenchida por DataTable.</summary>
        public static void FormatarMoeda(DataGridView g, params string[] colunas)
        {
            foreach (var c in colunas)
                if (g.Columns[c] is { } col)
                {
                    col.DefaultCellStyle.Format = "C2";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
        }

        public static void FormatarData(DataGridView g, string coluna, string formato = "dd/MM/yyyy HH:mm")
        {
            if (g.Columns[coluna] is { } col)
                col.DefaultCellStyle.Format = formato;
        }

        public static void AlinharDireita(DataGridView g, params string[] colunas)
        {
            foreach (var c in colunas)
                if (g.Columns[c] is { } col)
                {
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                    col.HeaderCell.Style.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
        }
    }
}
