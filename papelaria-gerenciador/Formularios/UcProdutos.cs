using System.Globalization;
using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>
    /// Cadastro de produtos: pesquisa, filtro por categoria e estoque baixo,
    /// cadastro com estoque inicial e inativação. Perfil VENDEDOR apenas consulta.
    /// </summary>
    public class UcProdutos : TelaCadastro<Produto>
    {
        private static readonly CultureInfo PtBr = new("pt-BR");
        private readonly ProdutoDAO _dao = new();
        private readonly CategoriaDAO _categoriaDao = new();
        private readonly bool _podeEditar;

        private readonly ComboBox cboFiltroCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox chkEstoqueBaixo = Opcao("Só estoque baixo");
        private readonly CheckBox chkInativos = Opcao("Mostrar inativos");

        private readonly TextBox txtNome = new() { MaxLength = 120 };
        private readonly TextBox txtCodigo = new() { MaxLength = 20, PlaceholderText = "Opcional" };
        private readonly ComboBox cboUnidade = new() { MaxLength = 5 };
        private readonly ComboBox cboCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly TextBox txtDescricao = new() { MaxLength = 255 };
        private readonly NumericUpDown nudCusto = Numero(0, 999999.99m, 2);
        private readonly NumericUpDown nudVenda = Numero(0, 999999.99m, 2);
        private readonly Label lblMargem = PainelEdicao.Info();
        private readonly NumericUpDown nudEstoqueInicial = Numero(0, 1000000);
        private readonly Panel pnlEstoqueInicial;
        private readonly Label lblQtdAtual = new()
        {
            AutoSize = false, Size = new Size(PainelEdicao.Meia, 48), Margin = new Padding(0, 0, 12, 8),
            TextAlign = ContentAlignment.MiddleLeft, Font = Tema.FonteNegrito,
        };
        private readonly NumericUpDown nudMinimo = Numero(0, 100000, 0, 5);
        private readonly TextBox txtLocal = new() { MaxLength = 40, PlaceholderText = "Ex.: Corredor 2, prateleira B" };
        private readonly Label lblInfo = PainelEdicao.Info();
        private readonly Button btnSituacao;

        public UcProdutos() : base("Produtos", "produto", false, "Nome, código de barras ou descrição")
        {
            // Somente ADMIN, GERENTE e ESTOQUISTA alteram produtos; VENDEDOR consulta.
            _podeEditar = Sessao.UsuarioLogado?.Perfil is PerfilUsuario.ADMIN or PerfilUsuario.GERENTE or PerfilUsuario.ESTOQUISTA;

            Filtros.Controls.Add(Campo("Categoria", cboFiltroCategoria, 200));
            Filtros.Controls.Add(chkEstoqueBaixo);
            Filtros.Controls.Add(chkInativos);
            chkEstoqueBaixo.CheckedChanged += (_, _) => Filtrar();
            chkInativos.CheckedChanged += (_, _) => Filtrar();

            cboUnidade.Items.AddRange(new object[] { "UN", "CX", "PCT", "RESMA", "KG", "M", "PAR", "KIT" });
            nudCusto.ValueChanged += (_, _) => AtualizarMargem();
            nudVenda.ValueChanged += (_, _) => AtualizarMargem();

            pnlEstoqueInicial = Campo("Estoque inicial", nudEstoqueInicial, PainelEdicao.Meia);
            btnSituacao = PainelEdicao.AcaoPerigo("Inativar produto", (_, _) => AlterarSituacao());
            Painel.Adicionar(
                Campo("Nome *", txtNome, PainelEdicao.Inteira),
                Linha(Campo("Categoria *", cboCategoria, 234), Campo("Unidade *", cboUnidade, 98)),
                Campo("Código de barras", txtCodigo, PainelEdicao.Inteira),
                Linha(Campo("Preço de custo (R$)", nudCusto, PainelEdicao.Meia), Campo("Preço de venda (R$) *", nudVenda, PainelEdicao.Meia)),
                lblMargem,
                Linha(pnlEstoqueInicial, lblQtdAtual, Campo("Estoque mínimo", nudMinimo, PainelEdicao.Meia)),
                Campo("Onde fica na loja", txtLocal, PainelEdicao.Inteira),
                Campo("Descrição", txtDescricao, PainelEdicao.Inteira),
                lblInfo,
                btnSituacao);

            Tema.AdicionarColuna(Tabela, nameof(Produto.Nome), "Produto", 200);
            Tema.AdicionarColuna(Tabela, nameof(Produto.CategoriaNome), "Categoria", 90);
            Tema.AdicionarColuna(Tabela, nameof(Produto.CodigoBarras), "Código", 80);
            var preco = Tema.AdicionarColuna(Tabela, nameof(Produto.PrecoVenda), "Preço", 60, "C2", true);
            preco.DefaultCellStyle.FormatProvider = PtBr;
            Tema.AdicionarColuna(Tabela, nameof(Produto.Quantidade), "Estoque", 50, alinharDireita: true);
            Tema.AdicionarColuna(Tabela, nameof(Produto.EstoqueMinimo), "Mínimo", 45, alinharDireita: true);
            Tabela.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || Tabela.Rows[e.RowIndex].DataBoundItem is not Produto p) return;
                if (!p.Ativo)
                    e.CellStyle!.ForeColor = Tema.TextoSecundario;
                else if (p.EstoqueBaixo && Tabela.Columns[e.ColumnIndex].Name == nameof(Produto.Quantidade))
                {
                    e.CellStyle!.ForeColor = Tema.Vermelho;
                    e.CellStyle.Font = Tema.FonteNegrito;
                }
            };

            if (!_podeEditar)
            {
                BtnNovo.Visible = false;
                LblDica.Text = "Consulte preço, estoque e localização dos produtos. Clique em um produto para ver os detalhes.";
                Painel.SomenteLeitura = true;
            }
            Montar();
        }

        protected override void AntesDeCarregar()
        {
            try
            {
                var categorias = _categoriaDao.Listar();
                cboCategoria.DataSource = categorias;
                cboCategoria.DisplayMember = nameof(Categoria.Nome);
                cboCategoria.ValueMember = nameof(Categoria.IdCategoria);

                var filtro = new List<Categoria> { new() { IdCategoria = 0, Nome = "Todas" } };
                filtro.AddRange(categorias);
                cboFiltroCategoria.DataSource = filtro;
                cboFiltroCategoria.DisplayMember = nameof(Categoria.Nome);
                cboFiltroCategoria.ValueMember = nameof(Categoria.IdCategoria);
                cboFiltroCategoria.SelectedIndexChanged += (_, _) => Filtrar();

                if (categorias.Count == 0 && _podeEditar)
                    Erro("Cadastre uma categoria antes de cadastrar produtos (menu Categorias).");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        protected override List<Produto> Listar()
        {
            var idCategoria = cboFiltroCategoria.SelectedValue is int id && id > 0 ? id : (int?)null;
            return _dao.Listar(TxtPesquisa.Text, idCategoria, chkInativos.Checked, chkEstoqueBaixo.Checked);
        }

        protected override int Id(Produto p) => p.IdProduto;

        protected override void ModoNovo()
        {
            base.ModoNovo();
            if (!_podeEditar)
            {
                Painel.Titulo.Text = "Detalhes do produto";
                Painel.Dica.Text = "Clique em um produto da lista para ver os detalhes.";
            }
        }

        protected override void ModoEdicao(Produto p)
        {
            base.ModoEdicao(p);
            if (!_podeEditar)
            {
                Painel.Titulo.Text = "Detalhes do produto";
                Painel.Dica.Text = "Somente consulta. Para alterar, fale com o gerente ou estoquista.";
            }
        }

        protected override void Limpar()
        {
            foreach (var t in new[] { txtNome, txtCodigo, txtDescricao, txtLocal }) t.Clear();
            cboUnidade.Text = "UN";
            if (cboCategoria.Items.Count > 0) cboCategoria.SelectedIndex = 0;
            nudCusto.Value = 0;
            nudVenda.Value = 0;
            nudEstoqueInicial.Value = 0;
            nudMinimo.Value = 5;
            pnlEstoqueInicial.Visible = true;
            lblQtdAtual.Visible = false;
            lblInfo.Text = "";
            btnSituacao.Visible = false;
            AtualizarMargem();
        }

        protected override void Preencher(Produto p)
        {
            txtNome.Text = p.Nome;
            txtCodigo.Text = p.CodigoBarras;
            cboUnidade.Text = p.Unidade;
            cboCategoria.SelectedValue = p.IdCategoria;
            txtDescricao.Text = p.Descricao;
            nudCusto.Value = Math.Min(p.PrecoCusto, nudCusto.Maximum);
            nudVenda.Value = Math.Min(p.PrecoVenda, nudVenda.Maximum);
            nudMinimo.Value = Math.Min(p.EstoqueMinimo, (int)nudMinimo.Maximum);
            txtLocal.Text = p.Localizacao;

            // A quantidade só muda por "Entrada e saída" ou por venda
            pnlEstoqueInicial.Visible = false;
            lblQtdAtual.Visible = true;
            lblQtdAtual.Text = $"Em estoque: {p.Quantidade} {p.Unidade}";
            lblQtdAtual.ForeColor = p.EstoqueBaixo ? Tema.Vermelho : Tema.Texto;

            lblInfo.Text = !p.Ativo ? "Produto INATIVO" : p.EstoqueBaixo ? "Estoque abaixo do mínimo: hora de repor." : "";
            lblInfo.ForeColor = p.EstoqueBaixo && p.Ativo ? Tema.Vermelho : Tema.TextoSecundario;
            btnSituacao.Visible = _podeEditar;
            btnSituacao.Text = p.Ativo ? "Inativar produto" : "Reativar produto";
            btnSituacao.ForeColor = p.Ativo ? Tema.Vermelho : Tema.Verde;
            AtualizarMargem();
        }

        private void AtualizarMargem()
        {
            if (nudCusto.Value <= 0 || nudVenda.Value <= 0)
            {
                lblMargem.Text = "";
                return;
            }
            var margem = (nudVenda.Value - nudCusto.Value) / nudCusto.Value * 100;
            lblMargem.Text = $"Lucro sobre o custo: {margem.ToString("N1", PtBr)}%";
            lblMargem.ForeColor = margem < 0 ? Tema.Vermelho : Tema.TextoSecundario;
        }

        protected override Produto? LerFormulario()
        {
            var nome = txtNome.Text.Trim();
            if (nome.Length < 2) { Erro("Informe o nome do produto.", txtNome); return null; }
            if (cboCategoria.SelectedValue is not int idCategoria) { Erro("Selecione a categoria.", cboCategoria); return null; }
            var unidade = cboUnidade.Text.Trim().ToUpperInvariant();
            if (unidade.Length == 0 || unidade.Length > 5) { Erro("Informe a unidade (até 5 letras, ex.: UN, CX).", cboUnidade); return null; }
            if (nudVenda.Value <= 0) { Erro("Informe o preço de venda.", nudVenda); return null; }
            if (nudVenda.Value < nudCusto.Value &&
                MessageBox.Show(this, "O preço de venda está menor que o custo. Deseja salvar mesmo assim?",
                    "Preço abaixo do custo", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return null;

            return new Produto
            {
                IdProduto = Selecionado?.IdProduto ?? 0,
                IdCategoria = idCategoria,
                CodigoBarras = Validacao.VazioParaNulo(txtCodigo.Text),
                Nome = nome,
                Descricao = Validacao.VazioParaNulo(txtDescricao.Text),
                Unidade = unidade,
                PrecoCusto = nudCusto.Value,
                PrecoVenda = nudVenda.Value,
                EstoqueMinimo = (int)nudMinimo.Value,
                Localizacao = Validacao.VazioParaNulo(txtLocal.Text),
            };
        }

        protected override void Gravar(Produto p, bool novo)
        {
            if (novo) _dao.Inserir(p, (int)nudEstoqueInicial.Value);
            else _dao.Atualizar(p);
        }

        private void AlterarSituacao()
        {
            if (Selecionado is not { } p) return;
            var ativar = !p.Ativo;
            if (!ativar && MessageBox.Show(this,
                    $"Inativar o produto \"{p.Nome}\"?\nEle deixará de aparecer nas vendas, mas o histórico será mantido.",
                    "Inativar produto", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                _dao.AlterarSituacao(p.IdProduto, ativar, p.Nome);
                AtualizarDepoisDe(p.IdProduto, ativar ? "Produto reativado." : "Produto inativado.");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }
    }
}
