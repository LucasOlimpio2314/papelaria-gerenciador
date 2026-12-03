using System.ComponentModel;
using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>
    /// Cadastro de combos e kits (N:N combos_produtos): nome, preço especial e os produtos que vêm no combo.
    /// Na Nova venda o combo aparece na busca como qualquer produto.
    /// </summary>
    public class UcCombos : TelaCadastro<Combo>
    {
        private readonly ComboDAO _dao = new();
        private readonly ProdutoDAO _produtoDao = new();
        private readonly BindingList<ItemCombo> _itens = new();
        private List<Produto> _produtos = new();

        private readonly CheckBox chkInativos = Opcao("Mostrar inativos");
        private readonly TextBox txtNome = new() { MaxLength = 80 };
        private readonly TextBox txtDescricao = new() { MaxLength = 255 };
        private readonly NumericUpDown nudPreco = Numero(0, 100000, 2);
        private readonly ComboBox cboProduto = new()
        {
            DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems,
        };
        private readonly NumericUpDown nudQtd = Numero(1, 1000, 0, 1);
        private readonly DataGridView dgvItens = Grade();
        private readonly Label lblResumo = new() { AutoSize = false, Size = new Size(PainelEdicao.Inteira, 64), ForeColor = Tema.TextoSecundario, Margin = new Padding(0, 6, 0, 4) };
        private readonly Button btnSituacao;
        /// <summary>true enquanto o preço foi sugerido pelo sistema (o usuário ainda não digitou um preço).</summary>
        private bool _precoSugerido = true;
        private bool _ajustandoPreco;

        public UcCombos() : base("Combos e kits", "combo", false, "Nome ou descrição do combo")
        {
            Filtros.Controls.Add(chkInativos);
            chkInativos.CheckedChanged += (_, _) => Filtrar();

            var btnAdicionar = Botao("Adicionar ao combo", true, (_, _) => AdicionarItem(), 166);
            var btnRemover = Botao("Remover selecionado", false, (_, _) => RemoverItem(), 166);
            btnAdicionar.Margin = new Padding(0, 0, 12, 8);
            btnRemover.Margin = new Padding(0, 0, 0, 8);
            btnSituacao = PainelEdicao.AcaoPerigo("Inativar combo", (_, _) => AlterarSituacao());

            dgvItens.Size = new Size(PainelEdicao.Inteira, 170);
            dgvItens.Margin = new Padding(0);
            dgvItens.AutoGenerateColumns = false;
            Tema.AdicionarColuna(dgvItens, nameof(ItemCombo.Produto), "Produto", 150);
            Tema.AdicionarColuna(dgvItens, nameof(ItemCombo.Quantidade), "Qtd.", 45, alinharDireita: true);
            Tema.AdicionarColuna(dgvItens, nameof(ItemCombo.Subtotal), "Preço normal", 70, "C2", true);
            Tema.TextoVazio(dgvItens, "Nenhum produto no combo ainda.\nEscolha um produto acima e clique em Adicionar.");
            dgvItens.DataSource = _itens;
            dgvItens.DataBindingComplete += (_, _) => dgvItens.ClearSelection();
            dgvItens.KeyDown += (_, e) => { if (e.KeyCode == Keys.Delete) { e.Handled = true; RemoverItem(); } };

            Painel.Adicionar(
                Campo("Nome do combo *", txtNome, PainelEdicao.Inteira),
                Campo("Descrição", txtDescricao, PainelEdicao.Inteira),
                Campo("Preço do combo (R$) *", nudPreco, PainelEdicao.Meia),
                Linha(Campo("Produto", cboProduto, 254), Campo("Qtd.", nudQtd, 78)),
                Linha(btnAdicionar, btnRemover),
                dgvItens,
                lblResumo,
                btnSituacao);

            Tema.AdicionarColuna(Tabela, nameof(Combo.Nome), "Combo", 160);
            Tema.AdicionarColuna(Tabela, nameof(Combo.QtdProdutos), "Produtos", 50, alinharDireita: true);
            Tema.AdicionarColuna(Tabela, nameof(Combo.PrecoNormal), "Preço normal", 70, "C2", true);
            Tema.AdicionarColuna(Tabela, nameof(Combo.Preco), "Preço do combo", 75, "C2", true);
            Tema.AdicionarColuna(Tabela, nameof(Combo.EconomiaPercentual), "Economia", 55, "0.#'%'", true);
            Tema.AdicionarColuna(Tabela, nameof(Combo.Disponivel), "Dá para montar", 65, alinharDireita: true);
            Tabela.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || Tabela.Rows[e.RowIndex].DataBoundItem is not Combo c) return;
                if (!c.Ativo) e.CellStyle!.ForeColor = Tema.TextoSecundario;
                else if (Tabela.Columns[e.ColumnIndex].DataPropertyName == nameof(Combo.Disponivel) && c.Disponivel == 0)
                    e.CellStyle!.ForeColor = Tema.Vermelho;
            };

            nudPreco.ValueChanged += (_, _) =>
            {
                if (!_ajustandoPreco) _precoSugerido = false;
                AtualizarResumo();
            };
            Montar();
        }

        protected override void AntesDeCarregar()
        {
            try
            {
                _produtos = _produtoDao.Listar();
                cboProduto.DataSource = _produtos;
                cboProduto.DisplayMember = nameof(Produto.Nome);
                cboProduto.ValueMember = nameof(Produto.IdProduto);
                cboProduto.SelectedIndex = -1;
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        protected override List<Combo> Listar() => _dao.Listar(TxtPesquisa.Text, chkInativos.Checked);
        protected override int Id(Combo c) => c.IdCombo;

        protected override void Limpar()
        {
            txtNome.Clear();
            txtDescricao.Clear();
            DefinirPreco(0);
            _precoSugerido = true;
            nudQtd.Value = 1;
            cboProduto.SelectedIndex = -1;
            _itens.Clear();
            btnSituacao.Visible = false;
            AtualizarResumo();
        }

        protected override void Preencher(Combo c)
        {
            txtNome.Text = c.Nome;
            txtDescricao.Text = c.Descricao;
            DefinirPreco(Math.Min(c.Preco, nudPreco.Maximum));
            _precoSugerido = false;
            _itens.Clear();
            foreach (var i in c.Itens)
                _itens.Add(new ItemCombo
                {
                    IdProduto = i.IdProduto, Produto = i.Produto, Quantidade = i.Quantidade,
                    PrecoUnitario = i.PrecoUnitario, EmEstoque = i.EmEstoque, ProdutoAtivo = i.ProdutoAtivo,
                });
            btnSituacao.Visible = true;
            btnSituacao.Text = c.Ativo ? "Inativar combo" : "Reativar combo";
            btnSituacao.ForeColor = c.Ativo ? Tema.Vermelho : Tema.Verde;
            AtualizarResumo();
        }

        protected override Combo? LerFormulario()
        {
            var nome = txtNome.Text.Trim();
            if (nome.Length < 3) { Erro("Informe o nome do combo (pelo menos 3 letras).", txtNome); return null; }
            if (_itens.Count == 0) { Erro("Adicione pelo menos um produto ao combo.", cboProduto); return null; }
            if (_itens.Count == 1 && _itens[0].Quantidade == 1)
            {
                Erro("Um combo precisa ter mais de uma unidade. Adicione outro produto ou aumente a quantidade.", cboProduto);
                return null;
            }
            if (nudPreco.Value <= 0) { Erro("Informe o preço do combo.", nudPreco); return null; }

            var combo = new Combo
            {
                IdCombo = Selecionado?.IdCombo ?? 0,
                Nome = nome,
                Descricao = Validacao.VazioParaNulo(txtDescricao.Text),
                Preco = nudPreco.Value,
                Itens = _itens.ToList(),
            };
            if (combo.Preco > combo.PrecoNormal)
            {
                Erro($"O preço do combo não pode ser maior que a soma dos produtos ({combo.PrecoNormal:C2}).", nudPreco);
                return null;
            }
            if (combo.Preco == combo.PrecoNormal)
            {
                var resposta = MessageBox.Show(this,
                    $"O preço do combo ({combo.Preco:C2}) é igual à soma dos produtos.\n" +
                    "O cliente não terá desconto. Salvar mesmo assim?",
                    "Preço do combo", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (resposta != DialogResult.Yes) { nudPreco.Focus(); return null; }
            }
            return combo;
        }

        protected override void Gravar(Combo c, bool novo) => _dao.Salvar(c);

        // ------------------------------------------------------------------ produtos do combo
        private void AdicionarItem()
        {
            if (cboProduto.SelectedItem is not Produto p)
            {
                Erro("Escolha um produto da lista.", cboProduto);
                return;
            }
            var qtd = (int)nudQtd.Value;
            var existente = _itens.FirstOrDefault(i => i.IdProduto == p.IdProduto);
            if (existente != null)
                existente.Quantidade += qtd;
            else
                _itens.Add(new ItemCombo
                {
                    IdProduto = p.IdProduto, Produto = p.Nome, Quantidade = qtd,
                    PrecoUnitario = p.PrecoVenda, EmEstoque = p.Quantidade, ProdutoAtivo = p.Ativo,
                });
            _itens.ResetBindings();
            SugerirPreco();
            AtualizarResumo();
            nudQtd.Value = 1;
            cboProduto.SelectedIndex = -1;
            cboProduto.Focus();
            Sucesso($"{qtd} × {p.Nome} no combo. Clique em Salvar para gravar.");
        }

        private void RemoverItem()
        {
            if (dgvItens.SelectedRows.Count == 0 || dgvItens.SelectedRows[0].DataBoundItem is not ItemCombo item)
            {
                Erro("Clique no produto do combo que deseja remover.");
                return;
            }
            _itens.Remove(item);
            SugerirPreco();
            AtualizarResumo();
        }

        /// <summary>Sugere o preço (10% abaixo do preço normal) enquanto o usuário não digitou um preço.</summary>
        private void SugerirPreco()
        {
            if (_precoSugerido)
                DefinirPreco(Math.Min(Math.Round(_itens.Sum(i => i.Subtotal) * 0.9m, 1), nudPreco.Maximum));
        }

        private void DefinirPreco(decimal valor)
        {
            _ajustandoPreco = true;
            nudPreco.Value = valor;
            _ajustandoPreco = false;
        }

        private void AtualizarResumo()
        {
            var normal = _itens.Sum(i => i.Subtotal);
            if (_itens.Count == 0)
            {
                lblResumo.Text = "";
                return;
            }
            var economia = normal - nudPreco.Value;
            var inativos = _itens.Where(i => !i.ProdutoAtivo).Select(i => i.Produto).ToList();
            lblResumo.ForeColor = economia > 0 && inativos.Count == 0 ? Tema.Verde : Tema.Vermelho;
            lblResumo.Text = $"Separados, os produtos custam {normal:C2}.\n" + (economia > 0
                ? $"O cliente economiza {economia:C2} ({economia / normal * 100:0.#}%)."
                : economia < 0 ? "O preço do combo está acima da soma dos produtos." : "O preço do combo não dá desconto ao cliente.")
                + (inativos.Count > 0 ? $"\nProduto inativo: {string.Join(", ", inativos)}. O combo não aparece na Nova venda." : "");
        }

        private void AlterarSituacao()
        {
            if (Selecionado is not { } c) return;
            if (c.Ativo && MessageBox.Show(this,
                    $"Inativar o combo \"{c.Nome}\"?\nEle deixa de aparecer na Nova venda. As vendas já feitas continuam no histórico.",
                    "Inativar combo", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                _dao.AlterarSituacao(c.IdCombo, !c.Ativo, c.Nome);
                AtualizarDepoisDe(c.IdCombo, c.Ativo ? "Combo inativado." : "Combo reativado.");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }
    }
}
