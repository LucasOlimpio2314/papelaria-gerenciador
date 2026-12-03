using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>Cadastro de fornecedores e dos produtos que cada um fornece (N:N fornecedores_produtos).</summary>
    public class UcFornecedores : TelaCadastro<Fornecedor>
    {
        private readonly FornecedorDAO _dao = new();
        private readonly ProdutoDAO _produtoDao = new();

        private readonly CheckBox chkInativos = Opcao("Mostrar inativos");
        private readonly Segmentos segAbas = new(PainelEdicao.Meia, 34, 2, "Dados", "Produtos fornecidos");
        private readonly FlowLayoutPanel pnlDados = PainelInterno();
        private readonly FlowLayoutPanel pnlProdutos = PainelInterno();

        private readonly TextBox txtRazao = new() { MaxLength = 150 };
        private readonly TextBox txtFantasia = new() { MaxLength = 120 };
        private readonly MaskedTextBox mskCnpj = new() { Mask = "00.000.000/0000-00", Culture = System.Globalization.CultureInfo.InvariantCulture, TextMaskFormat = MaskFormat.ExcludePromptAndLiterals };
        private readonly TextBox txtTelefone = new() { MaxLength = 20 };
        private readonly TextBox txtEmail = new() { MaxLength = 120 };
        private readonly TextBox txtCidade = new() { MaxLength = 80 };
        private readonly ComboBox cboUf = Lista(new object[] { "" }.Concat(Validacao.Ufs).ToArray());
        private readonly Button btnSituacao;

        private readonly ComboBox cboProduto = new()
        {
            DropDownStyle = ComboBoxStyle.DropDown,
            AutoCompleteMode = AutoCompleteMode.SuggestAppend,
            AutoCompleteSource = AutoCompleteSource.ListItems,
        };
        private readonly NumericUpDown nudPreco = Numero(0, 1000000, 2);
        private readonly NumericUpDown nudPrazo = Numero(0, 365, 0, 7);
        private readonly DataGridView dgvProdutos = Grade();

        public UcFornecedores() : base("Fornecedores", "fornecedor", false, "Razão social, fantasia, CNPJ ou cidade")
        {
            Filtros.Controls.Add(chkInativos);
            chkInativos.CheckedChanged += (_, _) => Filtrar();

            // ---- aba Dados ----
            btnSituacao = PainelEdicao.AcaoPerigo("Inativar fornecedor", (_, _) => AlterarSituacao());
            pnlDados.Controls.AddRange(new Control[]
            {
                Campo("Razão social *", txtRazao, PainelEdicao.Inteira),
                Campo("Nome fantasia", txtFantasia, PainelEdicao.Inteira),
                Linha(Campo("CNPJ *", mskCnpj, PainelEdicao.Meia), Campo("Telefone", txtTelefone, PainelEdicao.Meia)),
                Campo("E-mail", txtEmail, PainelEdicao.Inteira),
                Linha(Campo("Cidade", txtCidade, 254), Campo("UF", cboUf, 78)),
                btnSituacao,
            });

            // ---- aba Produtos fornecidos (N:N) ----
            var btnVincular = Botao("Vincular produto", true, (_, _) => VincularProduto(), PainelEdicao.Meia);
            var btnRemover = Botao("Remover selecionado", false, (_, _) => RemoverProduto(), PainelEdicao.Meia);
            btnVincular.Margin = btnRemover.Margin = new Padding(0, 0, 12, 10);
            dgvProdutos.Size = new Size(PainelEdicao.Inteira, 240);
            dgvProdutos.Margin = new Padding(0);
            dgvProdutos.AutoGenerateColumns = false;
            Tema.AdicionarColuna(dgvProdutos, nameof(ProdutoFornecido.Produto), "Produto", 150);
            Tema.AdicionarColuna(dgvProdutos, nameof(ProdutoFornecido.PrecoCompra), "Preço", 60, "C2", true);
            Tema.AdicionarColuna(dgvProdutos, nameof(ProdutoFornecido.PrazoEntregaDias), "Prazo (dias)", 55, alinharDireita: true);
            Tema.TextoVazio(dgvProdutos, "Nenhum produto vinculado ainda.");
            // a grade seleciona a 1ª linha sozinha; só fica selecionado o que o usuário clicar
            dgvProdutos.DataBindingComplete += (_, _) => dgvProdutos.ClearSelection();
            dgvProdutos.CellClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && dgvProdutos.Rows[e.RowIndex].DataBoundItem is ProdutoFornecido p)
                {
                    cboProduto.SelectedValue = p.IdProduto;
                    nudPreco.Value = p.PrecoCompra;
                    nudPrazo.Value = p.PrazoEntregaDias;
                }
            };
            pnlProdutos.Controls.AddRange(new Control[]
            {
                Campo("Produto", cboProduto, PainelEdicao.Inteira),
                Linha(Campo("Preço de compra (R$)", nudPreco, PainelEdicao.Meia), Campo("Prazo de entrega (dias)", nudPrazo, PainelEdicao.Meia)),
                Linha(btnVincular, btnRemover),
                dgvProdutos,
            });

            Painel.Adicionar(segAbas, pnlDados, pnlProdutos);
            segAbas.Alterado += (_, _) => MostrarAba();

            Tema.AdicionarColuna(Tabela, nameof(Fornecedor.RazaoSocial), "Razão social", 180);
            Tema.AdicionarColuna(Tabela, nameof(Fornecedor.NomeFantasia), "Fantasia", 110);
            Tema.AdicionarColuna(Tabela, nameof(Fornecedor.CnpjFormatado), "CNPJ", 110);
            Tema.AdicionarColuna(Tabela, nameof(Fornecedor.Telefone), "Telefone", 90);
            Tema.AdicionarColuna(Tabela, nameof(Fornecedor.Cidade), "Cidade", 80);
            Tema.AdicionarColuna(Tabela, nameof(Fornecedor.QtdProdutos), "Produtos", 50, alinharDireita: true);
            Tabela.CellFormatting += (_, e) =>
            {
                if (e.RowIndex >= 0 && Tabela.Rows[e.RowIndex].DataBoundItem is Fornecedor { Ativo: false })
                    e.CellStyle!.ForeColor = Tema.TextoSecundario;
            };
            Montar();
        }

        private static FlowLayoutPanel PainelInterno() => new()
        {
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true, Margin = new Padding(0, 6, 0, 0),
        };

        private void MostrarAba()
        {
            pnlDados.Visible = segAbas.Selecionado == 0;
            pnlProdutos.Visible = segAbas.Selecionado == 1;
            if (segAbas.Selecionado == 1 && Selecionado == null)
            {
                segAbas.Selecionar(0, false);
                pnlDados.Visible = true;
                pnlProdutos.Visible = false;
                Erro("Salve o fornecedor primeiro; depois vincule os produtos que ele fornece.");
            }
        }

        protected override void AntesDeCarregar()
        {
            try
            {
                cboProduto.DataSource = _produtoDao.Listar();
                cboProduto.DisplayMember = nameof(Produto.Nome);
                cboProduto.ValueMember = nameof(Produto.IdProduto);
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        protected override List<Fornecedor> Listar() => _dao.Listar(TxtPesquisa.Text, chkInativos.Checked);
        protected override int Id(Fornecedor f) => f.IdFornecedor;

        protected override void Limpar()
        {
            foreach (var t in new[] { txtRazao, txtFantasia, txtTelefone, txtEmail, txtCidade }) t.Clear();
            mskCnpj.Clear();
            cboUf.SelectedItem = "SP";
            btnSituacao.Visible = false;
            dgvProdutos.DataSource = null;
            segAbas.Selecionar(0, false);
            MostrarAba();
        }

        protected override void Preencher(Fornecedor f)
        {
            txtRazao.Text = f.RazaoSocial;
            txtFantasia.Text = f.NomeFantasia;
            mskCnpj.Text = f.Cnpj;
            txtTelefone.Text = f.Telefone;
            txtEmail.Text = f.Email;
            txtCidade.Text = f.Cidade;
            cboUf.SelectedItem = f.Uf ?? "";
            btnSituacao.Visible = true;
            btnSituacao.Text = f.Ativo ? "Inativar fornecedor" : "Reativar fornecedor";
            btnSituacao.ForeColor = f.Ativo ? Tema.Vermelho : Tema.Verde;
            CarregarProdutosFornecidos();
        }

        protected override Fornecedor? LerFormulario()
        {
            var razao = txtRazao.Text.Trim();
            var cnpj = Validacao.ApenasDigitos(mskCnpj.Text);
            var email = Validacao.VazioParaNulo(txtEmail.Text);
            if (segAbas.Selecionado != 0) { segAbas.Selecionar(0); }
            if (razao.Length < 3) { Erro("Informe a razão social.", txtRazao); return null; }
            if (!Validacao.CnpjValido(cnpj)) { Erro("CNPJ inválido. Confira os números.", mskCnpj); return null; }
            if (email != null && !Validacao.EmailValido(email)) { Erro("E-mail inválido.", txtEmail); return null; }

            return new Fornecedor
            {
                IdFornecedor = Selecionado?.IdFornecedor ?? 0,
                RazaoSocial = razao,
                NomeFantasia = Validacao.VazioParaNulo(txtFantasia.Text),
                Cnpj = cnpj,
                Email = email,
                Telefone = Validacao.VazioParaNulo(txtTelefone.Text),
                Cidade = Validacao.VazioParaNulo(txtCidade.Text),
                Uf = Validacao.VazioParaNulo(cboUf.SelectedItem as string),
                Endereco = Selecionado?.Endereco,
            };
        }

        protected override void Gravar(Fornecedor f, bool novo) => _dao.Salvar(f);

        private void AlterarSituacao()
        {
            if (Selecionado is not { } f) return;
            if (f.Ativo && MessageBox.Show(this,
                    $"Inativar o fornecedor \"{f.RazaoSocial}\"?\nO histórico de compras será mantido.",
                    "Inativar fornecedor", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                _dao.AlterarSituacao(f.IdFornecedor, !f.Ativo, f.RazaoSocial);
                AtualizarDepoisDe(f.IdFornecedor, f.Ativo ? "Fornecedor inativado." : "Fornecedor reativado.");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        // ------------------------------------------------------------------ produtos fornecidos
        private void CarregarProdutosFornecidos()
        {
            if (Selecionado == null) return;
            try { dgvProdutos.DataSource = _dao.ListarProdutos(Selecionado.IdFornecedor); }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        private void VincularProduto()
        {
            if (Selecionado == null) return;
            if (cboProduto.SelectedValue is not int idProduto) { Erro("Escolha um produto da lista.", cboProduto); return; }
            try
            {
                _dao.SalvarProduto(Selecionado.IdFornecedor, idProduto, nudPreco.Value, (int)nudPrazo.Value);
                CarregarProdutosFornecidos();
                Recarregar(Selecionado.IdFornecedor);
                Sucesso($"{cboProduto.Text} vinculado ao fornecedor.");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        private void RemoverProduto()
        {
            if (Selecionado == null) return;
            if (dgvProdutos.SelectedRows.Count == 0 || dgvProdutos.SelectedRows[0].DataBoundItem is not ProdutoFornecido p)
            {
                Erro("Clique no produto que deseja remover.");
                return;
            }
            if (MessageBox.Show(this, $"Remover \"{p.Produto}\" dos produtos deste fornecedor?", "Remover produto",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                _dao.RemoverProduto(Selecionado.IdFornecedor, p.IdProduto);
                CarregarProdutosFornecidos();
                Recarregar(Selecionado.IdFornecedor);
                Sucesso("Vínculo removido.");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }
    }
}
