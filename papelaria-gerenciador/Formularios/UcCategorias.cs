using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>Cadastro de categorias de produto (CRUD com pesquisa; exclui só se não houver produtos).</summary>
    public class UcCategorias : TelaCadastro<Categoria>
    {
        private readonly CategoriaDAO _dao = new();

        private readonly TextBox txtNome = new() { MaxLength = 60 };
        private readonly TextBox txtDescricao = new() { MaxLength = 255 };
        private readonly Label lblInfo = PainelEdicao.Info();
        private readonly Button btnExcluir;

        public UcCategorias() : base("Categorias", "categoria", true, "Nome ou descrição")
        {
            btnExcluir = PainelEdicao.AcaoPerigo("Excluir categoria", (_, _) => Excluir());
            Painel.Adicionar(
                Campo("Nome *", txtNome, PainelEdicao.Inteira),
                Campo("Descrição", txtDescricao, PainelEdicao.Inteira),
                lblInfo,
                btnExcluir);

            Tema.AdicionarColuna(Tabela, nameof(Categoria.Nome), "Nome", 120);
            Tema.AdicionarColuna(Tabela, nameof(Categoria.Descricao), "Descrição", 220);
            Tema.AdicionarColuna(Tabela, nameof(Categoria.QtdProdutos), "Produtos", 50, alinharDireita: true);
            Montar();
        }

        protected override List<Categoria> Listar() => _dao.Listar(TxtPesquisa.Text);
        protected override int Id(Categoria c) => c.IdCategoria;

        protected override void Limpar()
        {
            txtNome.Clear();
            txtDescricao.Clear();
            lblInfo.Text = "";
            btnExcluir.Visible = false;
        }

        protected override void Preencher(Categoria c)
        {
            txtNome.Text = c.Nome;
            txtDescricao.Text = c.Descricao;
            lblInfo.Text = c.QtdProdutos == 1 ? "1 produto nesta categoria" : $"{c.QtdProdutos} produtos nesta categoria";
            btnExcluir.Visible = true;
        }

        protected override Categoria? LerFormulario()
        {
            var nome = txtNome.Text.Trim();
            if (nome.Length == 0)
            {
                Erro("Informe o nome da categoria.", txtNome);
                return null;
            }
            return new Categoria
            {
                IdCategoria = Selecionado?.IdCategoria ?? 0,
                Nome = nome,
                Descricao = Validacao.VazioParaNulo(txtDescricao.Text),
            };
        }

        protected override void Gravar(Categoria c, bool novo)
        {
            if (novo) _dao.Inserir(c);
            else _dao.Atualizar(c);
        }

        private void Excluir()
        {
            if (Selecionado is not { } c) return;
            if (c.QtdProdutos > 0)
            {
                Erro($"Não é possível excluir: existem {c.QtdProdutos} produto(s) nesta categoria. Mude os produtos de categoria antes.");
                return;
            }
            var resposta = MessageBox.Show(this, $"Excluir a categoria \"{c.Nome}\"?\nEssa ação não pode ser desfeita.",
                "Excluir categoria", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (resposta != DialogResult.Yes) return;

            try
            {
                _dao.Excluir(c.IdCategoria, c.Nome);
                Recarregar();
                ModoNovo();
                Sucesso("Categoria excluída.");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }
    }
}
