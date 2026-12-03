using System.ComponentModel;
using System.Globalization;
using System.Text.RegularExpressions;
using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>
    /// Venda no estilo caixa de loja: digita o nome (ou passa o leitor no código de barras) e tecla Enter;
    /// promoção aplicada sozinha; total, troco e finalização (F10) em transação com baixa no estoque.
    /// </summary>
    public class UcNovaVenda : TelaBase
    {
        private static readonly CompareInfo Comparador = new CultureInfo("pt-BR").CompareInfo;
        private const CompareOptions SemAcentoNemCaixa = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;

        private readonly ProdutoDAO _produtoDao = new();
        private readonly ClienteDAO _clienteDao = new();
        private readonly VendaDAO _vendaDao = new();
        private readonly ComboDAO _comboDao = new();
        private readonly BindingList<ItemVenda> _carrinho = new();
        private List<Produto> _produtos = new();
        /// <summary>Produtos + combos (o combo aparece na busca como uma linha "Combo: nome", com id negativo).</summary>
        private List<Produto> _busca = new();
        private Dictionary<int, Combo> _combos = new();

        // ---- esquerda: busca, resultados e itens ----
        private readonly TextBox txtBusca = new()
        {
            PlaceholderText = "Digite o nome ou o código de barras do produto e tecle Enter",
            Font = new Font("Segoe UI", 13F),
        };
        private readonly NumericUpDown nudQtd = Numero(1, 100000, 0, 1);
        private readonly Panel pnlResultados = new() { Height = 260, Visible = false, BackColor = Color.White };
        private readonly DataGridView dgvResultados = Grade();
        private readonly DataGridView dgvCarrinho = Grade();

        // ---- direita: pagamento e totais ----
        private readonly ComboBox cboCliente = new()
        {
            DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems,
        };
        private readonly Segmentos segPagamento = new(151, 40, 2, "Dinheiro", "Débito", "Crédito", "PIX");
        private readonly NumericUpDown nudRecebido = Numero(0, 1000000, 2);
        private readonly Panel pnlRecebido;
        private readonly Label lblTroco = new() { AutoSize = true, Font = Tema.FonteNegrito, Margin = new Padding(0, 0, 0, 8) };
        private readonly Label lblSubtotal = ValorResumo();
        private readonly Label lblDescontos = ValorResumo();
        private readonly Label lblTotal = new()
        {
            AutoSize = false, Dock = DockStyle.Top, Height = 52, TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI Semibold", 26F), ForeColor = Tema.Texto, Text = "R$ 0,00",
        };
        private readonly Button btnFinalizar = new() { Text = "Finalizar venda    F10", Dock = DockStyle.Top, Height = 54 };

        public UcNovaVenda() : base("Nova venda",
            "Digite o nome do produto ou do combo (ou passe o leitor de código de barras) e tecle Enter. Para concluir, tecle F10.")
        {
            // ================= direita =================
            var direita = new Panel { Width = 370, BackColor = Color.White, Padding = new Padding(24, 18, 24, 20) };
            Tema.BordaFina(direita);

            var topoDireita = new FlowLayoutPanel { Dock = DockStyle.Top, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true };
            var tituloPagamento = Secao("Pagamento");
            tituloPagamento.Width = 318;
            pnlRecebido = Campo("Valor recebido em dinheiro (para calcular o troco)", nudRecebido, 318);
            topoDireita.Controls.AddRange(new Control[]
            {
                tituloPagamento,
                Campo("Cliente (opcional)", cboCliente, 318),
                new Label { Text = "Forma de pagamento", AutoSize = true, ForeColor = Tema.TextoSecundario, Font = Tema.FonteRotulo, Margin = new Padding(0, 0, 0, 4) },
                segPagamento,
                pnlRecebido,
                lblTroco,
            });

            var totais = new Panel { Dock = DockStyle.Bottom, Height = 250 };
            var cancelar = new Button { Text = "Cancelar esta venda", Dock = DockStyle.Top, Height = 34 };
            Tema.EstilizarBotaoLink(cancelar, Tema.TextoSecundario);
            cancelar.Click += (_, _) => CancelarVenda();
            Tema.EstilizarBotaoSucesso(btnFinalizar);
            btnFinalizar.Font = new Font("Segoe UI Semibold", 12F);
            btnFinalizar.Click += (_, _) => Finalizar();
            // ordem inversa: o último adicionado fica em cima
            totais.Controls.Add(cancelar);
            totais.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 8 });
            totais.Controls.Add(btnFinalizar);
            totais.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 12 });
            totais.Controls.Add(lblTotal);
            totais.Controls.Add(LinhaResumo("Total a pagar", null, 22));
            totais.Controls.Add(LinhaResumo("Promoções e combos", lblDescontos, 26));
            totais.Controls.Add(LinhaResumo("Subtotal", lblSubtotal, 34));
            totais.Paint += (_, e) =>
            {
                using var caneta = new Pen(Tema.Borda);
                e.Graphics.DrawLine(caneta, 0, 0, totais.Width, 0);
            };

            direita.Controls.Add(topoDireita);
            direita.Controls.Add(totais);
            AdicionarLateral(direita);

            // ================= esquerda =================
            var pnlBusca = new Panel { Height = 70 };
            var lblBusca = new Label { Text = "Produto", AutoSize = true, Location = new Point(-2, 0), ForeColor = Tema.TextoSecundario, Font = Tema.FonteRotulo };
            var lblQtd = new Label { Text = "Quantidade", AutoSize = true, ForeColor = Tema.TextoSecundario, Font = Tema.FonteRotulo, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            txtBusca.Location = new Point(0, 20);
            txtBusca.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            nudQtd.Font = new Font("Segoe UI", 13F);
            nudQtd.Width = 100;
            nudQtd.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            pnlBusca.Controls.AddRange(new Control[] { lblBusca, txtBusca, lblQtd, nudQtd });
            pnlBusca.Resize += (_, _) =>
            {
                nudQtd.Location = new Point(pnlBusca.Width - nudQtd.Width, 20);
                lblQtd.Location = new Point(nudQtd.Left - 2, 0);
                txtBusca.Width = nudQtd.Left - 12;
            };
            AdicionarTopo(pnlBusca);

            var dicaResultados = new Label
            {
                Dock = DockStyle.Bottom, Height = 30, ForeColor = Tema.TextoSecundario, Padding = new Padding(8, 0, 0, 0),
                Text = "↑ ↓ escolhe o produto  ·  Enter adiciona  ·  Esc limpa  ·  Dica: 3*caneta adiciona 3 unidades",
                TextAlign = ContentAlignment.MiddleLeft, BackColor = Tema.Fundo,
            };
            dgvResultados.Dock = DockStyle.Fill;
            pnlResultados.Controls.Add(dgvResultados);
            pnlResultados.Controls.Add(dicaResultados);
            Tema.BordaFina(pnlResultados);
            AdicionarTopo(pnlResultados);

            var cabCarrinho = new Panel { Height = 44 };
            var tituloItens = Secao("Itens da venda");
            tituloItens.Dock = DockStyle.Left;
            tituloItens.Width = 200;
            var dicaItens = new Label
            {
                Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, ForeColor = Tema.TextoSecundario,
                Text = "Clique em um item:  + e − mudam a quantidade  ·  Delete remove",
            };
            cabCarrinho.Controls.Add(dicaItens);
            cabCarrinho.Controls.Add(tituloItens);
            AdicionarTopo(cabCarrinho);
            AdicionarCorpo(dgvCarrinho);

            // ---- grades ----
            dgvResultados.AutoGenerateColumns = false;
            Tema.AdicionarColuna(dgvResultados, nameof(Produto.Nome), "Produto", 200);
            Tema.AdicionarColuna(dgvResultados, nameof(Produto.CodigoBarras), "Código", 80);
            Tema.AdicionarColuna(dgvResultados, nameof(Produto.PrecoVenda), "Preço", 55, "C2", true);
            Tema.AdicionarColuna(dgvResultados, nameof(Produto.Quantidade), "Em estoque", 50, alinharDireita: true);
            Tema.AdicionarColuna(dgvResultados, nameof(Produto.PromocaoPercentual), "Desconto", 50, "0.##'%';;''", true);
            Tema.TextoVazio(dgvResultados, "Nenhum produto encontrado com esse nome ou código.");
            dgvResultados.CellDoubleClick += (_, e) => { if (e.RowIndex >= 0) AdicionarSelecionado(); };
            dgvResultados.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter) { e.Handled = true; AdicionarSelecionado(); }
            };
            dgvResultados.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || dgvResultados.Rows[e.RowIndex].DataBoundItem is not Produto p) return;
                if (p.Quantidade <= 0) e.CellStyle!.ForeColor = Tema.TextoSecundario;
                else if (p.IdProduto < 0) e.CellStyle!.ForeColor = Tema.Primaria;   // combo
            };

            dgvCarrinho.AutoGenerateColumns = false;
            Tema.AdicionarColuna(dgvCarrinho, nameof(ItemVenda.Produto), "Produto", 200);
            Tema.AdicionarColuna(dgvCarrinho, nameof(ItemVenda.Quantidade), "Qtd.", 40, alinharDireita: true);
            Tema.AdicionarColuna(dgvCarrinho, nameof(ItemVenda.PrecoUnitario), "Preço", 60, "C2", true);
            Tema.AdicionarColuna(dgvCarrinho, nameof(ItemVenda.Desconto), "Desconto", 60, "C2", true);
            Tema.AdicionarColuna(dgvCarrinho, nameof(ItemVenda.Subtotal), "Subtotal", 65, "C2", true);
            Tema.TextoVazio(dgvCarrinho, "Nenhum produto na venda ainda.\nComece digitando o nome do produto no campo acima.");
            dgvCarrinho.DataSource = _carrinho;
            dgvCarrinho.KeyDown += DgvCarrinho_KeyDown;

            // ---- eventos ----
            txtBusca.TextChanged += (_, _) => Pesquisar();
            txtBusca.KeyDown += TxtBusca_KeyDown;
            segPagamento.Alterado += (_, _) => AtualizarTotais();
            nudRecebido.ValueChanged += (_, _) => AtualizarTotais();

            Load += (_, _) =>
            {
                CarregarClientes();
                CarregarProdutos();
                AtualizarTotais();
                txtBusca.Focus();
            };
        }

        private static Label ValorResumo() => new() { Dock = DockStyle.Right, Width = 150, TextAlign = ContentAlignment.MiddleRight, ForeColor = Tema.Texto };

        private static Panel LinhaResumo(string texto, Label? valor, int altura)
        {
            var linha = new Panel { Dock = DockStyle.Top, Height = altura };
            if (valor != null) linha.Controls.Add(valor);
            linha.Controls.Add(new Label
            {
                Text = texto, Dock = DockStyle.Left, Width = 170, ForeColor = Tema.TextoSecundario,
                TextAlign = valor == null ? ContentAlignment.BottomLeft : ContentAlignment.MiddleLeft,
            });
            return linha;
        }

        private string FormaPagamento => VendaDAO.FormasPagamento[segPagamento.Selecionado];

        private string PagamentoPorExtenso() => segPagamento.Selecionado switch
        {
            0 => "em dinheiro",
            1 => "no cartão de débito",
            2 => "no cartão de crédito",
            _ => "no PIX",
        };

        // ------------------------------------------------------------------ dados
        private void CarregarClientes()
        {
            try
            {
                var lista = new List<Cliente> { new() { IdCliente = 0, Nome = "Consumidor (não identificado)" } };
                lista.AddRange(_clienteDao.Listar());
                cboCliente.DataSource = lista;
                cboCliente.DisplayMember = nameof(Cliente.Nome);
                cboCliente.ValueMember = nameof(Cliente.IdCliente);
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        private void CarregarProdutos()
        {
            try
            {
                _produtos = _produtoDao.Listar();
                _combos = _comboDao.Listar().Where(c => c.Itens.All(i => i.ProdutoAtivo)).ToDictionary(c => c.IdCombo);
                _busca = _produtos.Concat(_combos.Values.Select(c => new Produto
                {
                    IdProduto = -c.IdCombo,
                    Nome = "Combo: " + c.Nome,
                    PrecoVenda = c.PrecoVenda,
                    Quantidade = c.Disponivel,
                    PromocaoPercentual = c.EconomiaPercentual,
                    Descricao = c.Descricao,
                })).ToList();
                Pesquisar();
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        /// <summary>Separa "3*caneta" em quantidade 3 e texto "caneta".</summary>
        private (int? qtd, string texto) LerBusca()
        {
            var m = Regex.Match(txtBusca.Text.Trim(), @"^(\d{1,5})\s*\*\s*(.*)$");
            return m.Success ? (int.Parse(m.Groups[1].Value), m.Groups[2].Value.Trim()) : (null, txtBusca.Text.Trim());
        }

        private void Pesquisar()
        {
            var (_, texto) = LerBusca();
            if (texto.Length == 0)
            {
                pnlResultados.Visible = false;
                return;
            }
            var encontrados = _busca
                .Where(p => p.CodigoBarras == texto
                            || (p.CodigoBarras?.StartsWith(texto) ?? false)
                            || Comparador.IndexOf(p.Nome, texto, SemAcentoNemCaixa) >= 0)
                .OrderByDescending(p => p.CodigoBarras == texto)
                .ThenBy(p => Comparador.IndexOf(p.Nome, texto, SemAcentoNemCaixa) == 0 ? 0 : 1)
                .ThenBy(p => p.Nome)
                .Take(50)
                .ToList();
            dgvResultados.DataSource = encontrados;
            pnlResultados.Visible = true;
            if (dgvResultados.Rows.Count > 0)
                dgvResultados.CurrentCell = dgvResultados.Rows[0].Cells[0];
        }

        private void MoverSelecao(int passo)
        {
            if (dgvResultados.Rows.Count == 0) return;
            var atual = dgvResultados.CurrentRow?.Index ?? 0;
            var novo = Math.Clamp(atual + passo, 0, dgvResultados.Rows.Count - 1);
            dgvResultados.CurrentCell = dgvResultados.Rows[novo].Cells[0];
        }

        private void TxtBusca_KeyDown(object? sender, KeyEventArgs e)
        {
            switch (e.KeyCode)
            {
                case Keys.Down: e.Handled = true; MoverSelecao(1); break;
                case Keys.Up: e.Handled = true; MoverSelecao(-1); break;
                case Keys.Enter:
                    e.SuppressKeyPress = true;
                    if (txtBusca.Text.Trim().Length == 0)
                    {
                        if (_carrinho.Count > 0) Erro("Para concluir a venda, tecle F10 ou clique em Finalizar venda.");
                        return;
                    }
                    AdicionarSelecionado();
                    break;
            }
        }

        // ------------------------------------------------------------------ itens
        private void AdicionarSelecionado()
        {
            if (!pnlResultados.Visible || dgvResultados.CurrentRow?.DataBoundItem is not Produto p)
            {
                Erro("Nenhum produto encontrado. Confira o nome ou o código.", txtBusca);
                return;
            }
            var (qtdDigitada, _) = LerBusca();
            var qtd = qtdDigitada ?? (int)nudQtd.Value;
            if (p.IdProduto < 0 && _combos.TryGetValue(-p.IdProduto, out var combo))
                AdicionarCombo(combo, qtd);
            else
                Adicionar(p, qtd);
        }

        /// <summary>Quantas unidades de cada produto o carrinho usa (somando os produtos de dentro dos combos).</summary>
        private Dictionary<int, int> Demanda()
        {
            var d = new Dictionary<int, int>();
            void Somar(int id, int q) => d[id] = d.GetValueOrDefault(id) + q;
            foreach (var i in _carrinho)
                if (i.EhCombo) foreach (var c in i.Componentes) Somar(c.IdProduto, c.Quantidade * i.Quantidade);
                else Somar(i.IdProduto, i.Quantidade);
            return d;
        }

        /// <summary>Confere se o estoque dá para o carrinho mais o que se quer adicionar. Devolve a mensagem de erro ou null.</summary>
        private string? FaltaEstoque(IEnumerable<(int idProduto, int qtd)> adicionar)
        {
            var demanda = Demanda();
            foreach (var (id, q) in adicionar) demanda[id] = demanda.GetValueOrDefault(id) + q;
            foreach (var (id, q) in demanda)
            {
                var p = _produtos.FirstOrDefault(x => x.IdProduto == id);
                if (p == null) return "Um dos produtos não está mais disponível para venda.";
                if (q > p.Quantidade)
                    return p.Quantidade <= 0
                        ? $"{p.Nome} está sem estoque."
                        : $"Estoque insuficiente de {p.Nome}: só há {p.Quantidade} {p.Unidade}.";
            }
            return null;
        }

        private void AdicionarCombo(Combo combo, int qtd)
        {
            if (qtd <= 0)
            {
                Erro("A quantidade precisa ser maior que zero.", txtBusca);
                return;
            }
            if (FaltaEstoque(combo.Itens.Select(i => (i.IdProduto, i.Quantidade * qtd))) is { } falta)
            {
                Erro($"Não dá para vender o combo {combo.Nome}. {falta}", txtBusca);
                return;
            }
            var existente = _carrinho.FirstOrDefault(i => i.IdCombo == combo.IdCombo);
            if (existente != null)
                existente.Quantidade += qtd;
            else
                _carrinho.Add(new ItemVenda
                {
                    IdCombo = combo.IdCombo,
                    Produto = "Combo: " + combo.Nome,
                    Quantidade = qtd,
                    PrecoUnitario = combo.PrecoNormal,
                    PrecoCombo = combo.PrecoVenda,
                    Componentes = combo.Itens,
                    Disponivel = combo.Disponivel,
                });
            _carrinho.ResetBindings();

            var linha = _carrinho.IndexOf(existente ?? _carrinho[^1]);
            dgvCarrinho.CurrentCell = dgvCarrinho.Rows[linha].Cells[0];
            Sucesso($"{qtd} × combo {combo.Nome} adicionado. Economia de {combo.Economia * qtd:C2}.");

            nudQtd.Value = 1;
            txtBusca.Clear();
            txtBusca.Focus();
            AtualizarTotais();
        }

        private void Adicionar(Produto p, int qtd)
        {
            if (qtd <= 0)
            {
                Erro("A quantidade precisa ser maior que zero.", txtBusca);
                return;
            }
            var existente = _carrinho.FirstOrDefault(i => !i.EhCombo && i.IdProduto == p.IdProduto);
            var total = qtd + (existente?.Quantidade ?? 0);
            if (FaltaEstoque(new[] { (p.IdProduto, qtd) }) is { } falta)
            {
                Erro(falta, txtBusca);
                return;
            }

            if (existente != null)
                existente.Quantidade = total;
            else
                _carrinho.Add(new ItemVenda
                {
                    IdProduto = p.IdProduto,
                    Produto = p.Nome,
                    Quantidade = qtd,
                    PrecoUnitario = p.PrecoVenda,
                    PercentualDesconto = p.PromocaoPercentual,
                    Disponivel = p.Quantidade,
                });
            _carrinho.ResetBindings();

            var linha = _carrinho.IndexOf(existente ?? _carrinho[^1]);
            dgvCarrinho.CurrentCell = dgvCarrinho.Rows[linha].Cells[0];
            Sucesso($"{qtd} × {p.Nome} adicionado." + (p.PromocaoPercentual > 0 ? $" Promoção de {p.PromocaoPercentual:0.##}% aplicada." : ""));

            nudQtd.Value = 1;
            txtBusca.Clear();
            txtBusca.Focus();
            AtualizarTotais();
        }

        private void DgvCarrinho_KeyDown(object? sender, KeyEventArgs e)
        {
            if (dgvCarrinho.CurrentRow?.DataBoundItem is not ItemVenda item) return;
            switch (e.KeyCode)
            {
                case Keys.Add or Keys.Oemplus:
                    var mais = item.EhCombo
                        ? item.Componentes.Select(c => (c.IdProduto, c.Quantidade))
                        : new[] { (item.IdProduto, 1) };
                    if (FaltaEstoque(mais) is { } falta) { Erro(falta); break; }
                    item.Quantidade++;
                    break;
                case Keys.Subtract or Keys.OemMinus:
                    if (item.Quantidade > 1) item.Quantidade--;
                    else _carrinho.Remove(item);
                    break;
                case Keys.Delete:
                    _carrinho.Remove(item);
                    break;
                default:
                    return;
            }
            e.Handled = true;
            _carrinho.ResetBindings();
            AtualizarTotais();
        }

        // ------------------------------------------------------------------ totais e finalização
        private decimal Total => _carrinho.Sum(i => i.Subtotal);

        private void AtualizarTotais()
        {
            lblSubtotal.Text = _carrinho.Sum(i => i.Bruto).ToString("C2");
            var desconto = _carrinho.Sum(i => i.Desconto);
            lblDescontos.Text = desconto > 0 ? "− " + desconto.ToString("C2") : "R$ 0,00";
            lblDescontos.ForeColor = desconto > 0 ? Tema.Verde : Tema.Texto;
            lblTotal.Text = Total.ToString("C2");

            var dinheiro = FormaPagamento == "DINHEIRO";
            pnlRecebido.Visible = dinheiro;
            lblTroco.Visible = dinheiro && nudRecebido.Value > 0;
            if (nudRecebido.Value >= Total)
            {
                lblTroco.Text = $"Troco: {nudRecebido.Value - Total:C2}";
                lblTroco.ForeColor = Tema.Verde;
            }
            else
            {
                lblTroco.Text = $"Faltam {Total - nudRecebido.Value:C2}";
                lblTroco.ForeColor = Tema.Vermelho;
            }
        }

        private void Finalizar()
        {
            if (_carrinho.Count == 0)
            {
                Erro("Adicione pelo menos um produto antes de finalizar.", txtBusca);
                return;
            }
            int? idCliente = null;
            if (cboCliente.SelectedItem is Cliente c) idCliente = c.IdCliente > 0 ? c.IdCliente : null;
            else if (cboCliente.Text.Trim().Length > 0)
            {
                Erro("Cliente não encontrado. Escolha um nome da lista ou deixe \"Consumidor\".", cboCliente);
                return;
            }

            var forma = FormaPagamento;
            if (forma == "DINHEIRO" && nudRecebido.Value > 0 && nudRecebido.Value < Total)
            {
                Erro("O valor recebido é menor que o total da venda.", nudRecebido);
                return;
            }

            var total = Total;
            var resposta = MessageBox.Show(this, $"Confirmar a venda de {total:C2} {PagamentoPorExtenso()}?",
                "Finalizar venda", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (resposta != DialogResult.Yes) return;

            try
            {
                var troco = forma == "DINHEIRO" && nudRecebido.Value > 0 ? $"  Troco: {nudRecebido.Value - total:C2}." : "";
                var idVenda = _vendaDao.Registrar(idCliente, forma, _carrinho.ToList());
                LimparVenda();
                CarregarProdutos();
                Sucesso($"Venda nº {idVenda} registrada: {total:C2}.{troco}");
            }
            catch (Exception ex)
            {
                Erro(Validacao.MensagemErro(ex));
                CarregarProdutos();
            }
        }

        private void LimparVenda()
        {
            _carrinho.Clear();
            nudRecebido.Value = 0;
            if (cboCliente.Items.Count > 0) cboCliente.SelectedIndex = 0;
            segPagamento.Selecionar(0, false);
            txtBusca.Clear();
            nudQtd.Value = 1;
            AtualizarTotais();
            txtBusca.Focus();
        }

        private void CancelarVenda()
        {
            if (_carrinho.Count == 0) { LimparVenda(); return; }
            if (MessageBox.Show(this, "Cancelar esta venda e limpar todos os itens?", "Cancelar venda",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
            {
                LimparVenda();
                Sucesso("Venda cancelada. Pronto para a próxima.");
            }
        }

        protected override bool Atalho(Keys tecla)
        {
            switch (tecla)
            {
                case Keys.F10: Finalizar(); return true;
                case Keys.F2: txtBusca.Focus(); txtBusca.SelectAll(); return true;
                case Keys.Escape when txtBusca.Text.Length > 0: txtBusca.Clear(); txtBusca.Focus(); return true;
                default: return false;
            }
        }

        public override bool PodeSair() =>
            _carrinho.Count == 0 ||
            MessageBox.Show(this, $"Há uma venda em andamento com {_carrinho.Count} item(ns). Sair e descartar a venda?",
                "Venda em andamento", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;
    }
}
