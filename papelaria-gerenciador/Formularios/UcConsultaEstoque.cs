using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>Consulta de estoque: saldo, mínimo, localização e valor, com filtros e destaque do que precisa repor.</summary>
    public class UcConsultaEstoque : TelaBase
    {
        private readonly ProdutoDAO _produtoDao = new();
        private readonly CategoriaDAO _categoriaDao = new();
        private readonly TextBox txtFiltro = CaixaBusca("Nome ou código de barras");
        private readonly ComboBox cboCategoria = new() { DropDownStyle = ComboBoxStyle.DropDownList };
        private readonly CheckBox chkBaixo = Opcao("Só o que precisa repor");
        private readonly DataGridView dgv = Grade();
        private readonly Label _produtos, _unidades, _valor, _baixo;

        public UcConsultaEstoque() : base("Consulta de estoque",
            "Produtos marcados como \"Repor\" estão no estoque mínimo ou abaixo. Para dar entrada, use Entrada e saída.")
        {
            BotoesExportar(() => new Exportacao.DadosExportacao
            {
                Titulo = "Consulta de estoque",
                Subtitulo = $"Categoria: {cboCategoria.Text}" + (chkBaixo.Checked ? "  ·  Só o que precisa repor" : "") +
                            (txtFiltro.Text.Trim().Length > 0 ? $"  ·  Pesquisa: {txtFiltro.Text.Trim()}" : ""),
                Indicadores = new()
                {
                    ("Produtos", _produtos!.Text), ("Unidades em estoque", _unidades!.Text),
                    ("Valor em estoque (custo)", _valor!.Text), ("Precisam repor", _baixo!.Text),
                },
                Grade = dgv,
                NomeArquivo = $"estoque_{DateTime.Today:yyyyMMdd}",
            });

            AdicionarTopo(Linha(Campo("Pesquisar", txtFiltro, 300), Campo("Categoria", cboCategoria, 200), chkBaixo));

            var cartoes = new FlowLayoutPanel { Height = 108, WrapContents = false, Padding = new Padding(0, 4, 0, 12) };
            Label Cartao(string titulo, Color? cor = null)
            {
                var (c, v, _) = Indicador(titulo, cor, 200);
                cartoes.Controls.Add(c);
                return v;
            }
            _produtos = Cartao("Produtos");
            _unidades = Cartao("Unidades em estoque");
            _valor = Cartao("Valor em estoque (custo)");
            _baixo = Cartao("Precisam repor", Tema.Vermelho);
            AdicionarTopo(cartoes);
            AdicionarCorpo(dgv);

            dgv.AutoGenerateColumns = false;
            Tema.AdicionarColuna(dgv, nameof(Produto.Nome), "Produto", 200);
            Tema.AdicionarColuna(dgv, nameof(Produto.CategoriaNome), "Categoria", 100);
            Tema.AdicionarColuna(dgv, nameof(Produto.Quantidade), "Em estoque", 60, alinharDireita: true);
            Tema.AdicionarColuna(dgv, nameof(Produto.EstoqueMinimo), "Mínimo", 50, alinharDireita: true);
            Tema.AdicionarColuna(dgv, nameof(Produto.Unidade), "Un.", 35);
            Tema.AdicionarColuna(dgv, nameof(Produto.SituacaoEstoque), "Situação", 60);
            Tema.AdicionarColuna(dgv, nameof(Produto.Localizacao), "Onde fica", 70);
            Tema.AdicionarColuna(dgv, nameof(Produto.PrecoCusto), "Custo", 55, "C2", true);
            Tema.AdicionarColuna(dgv, nameof(Produto.ValorEstoque), "Valor em estoque", 70, "C2", true);
            Tema.TextoVazio(dgv, "Nenhum produto encontrado.");
            dgv.CellFormatting += (_, e) =>
            {
                if (e.RowIndex < 0 || dgv.Rows[e.RowIndex].DataBoundItem is not Produto { EstoqueBaixo: true }) return;
                var coluna = dgv.Columns[e.ColumnIndex].Name;
                if (coluna is nameof(Produto.Quantidade) or nameof(Produto.SituacaoEstoque))
                {
                    e.CellStyle!.ForeColor = Tema.Vermelho;
                    e.CellStyle.Font = Tema.FonteNegrito;
                }
            };

            txtFiltro.TextChanged += (_, _) => Carregar();
            chkBaixo.CheckedChanged += (_, _) => Carregar();
            Load += (_, _) =>
            {
                try
                {
                    var categorias = new List<Categoria> { new() { IdCategoria = 0, Nome = "Todas" } };
                    categorias.AddRange(_categoriaDao.Listar());
                    cboCategoria.DataSource = categorias;
                    cboCategoria.DisplayMember = nameof(Categoria.Nome);
                    cboCategoria.ValueMember = nameof(Categoria.IdCategoria);
                    cboCategoria.SelectedIndexChanged += (_, _) => Carregar();
                }
                catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
                Carregar();
            };
        }

        private void Carregar()
        {
            try
            {
                var idCategoria = cboCategoria.SelectedValue is int id && id > 0 ? id : (int?)null;
                var lista = _produtoDao.Listar(txtFiltro.Text, idCategoria, false, chkBaixo.Checked);
                dgv.DataSource = lista;
                _produtos.Text = lista.Count.ToString("N0");
                _unidades.Text = lista.Sum(p => p.Quantidade).ToString("N0");
                _valor.Text = lista.Sum(p => p.ValorEstoque).ToString("C2");
                _baixo.Text = lista.Count(p => p.EstoqueBaixo).ToString("N0");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }

        protected override bool Atalho(Keys tecla)
        {
            if (tecla == (Keys.Control | Keys.F)) { txtFiltro.Focus(); return true; }
            return false;
        }
    }
}
