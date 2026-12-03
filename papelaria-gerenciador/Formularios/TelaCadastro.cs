using papelaria_gerenciador.Dados;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>
    /// Base das telas de cadastro (Clientes, Produtos, Categorias, Fornecedores, Usuários).
    /// Todas funcionam igual:
    ///  - pesquisa no topo e lista à esquerda; clique (ou ↑↓) em um item abre a edição;
    ///  - formulário à direita com Salvar/Cancelar sempre no mesmo lugar;
    ///  - "+ Novo" no canto superior direito;
    ///  - atalhos: Ctrl+N novo, Ctrl+S salvar, Esc cancelar, Ctrl+F pesquisar, Enter próximo campo.
    /// </summary>
    public abstract class TelaCadastro<T> : TelaBase where T : class
    {
        private readonly string _singular;
        private readonly bool _feminino;
        private readonly System.Windows.Forms.Timer _tmrPesquisa = new() { Interval = 300 };
        private bool _carregando;

        protected readonly TextBox TxtPesquisa;
        protected readonly FlowLayoutPanel Filtros;
        protected readonly Label LblContador = new() { AutoSize = true, Margin = new Padding(8, 28, 0, 0), ForeColor = Tema.TextoSecundario };
        protected readonly DataGridView Tabela = Grade();
        protected readonly PainelEdicao Painel;
        protected readonly Button BtnNovo;
        protected readonly Button BtnSalvar = new() { Text = "Salvar" };
        protected readonly Button BtnCancelar = new() { Text = "Cancelar" };

        /// <summary>Item em edição (null = cadastrando um novo).</summary>
        protected T? Selecionado { get; private set; }

        protected TelaCadastro(string titulo, string singular, bool feminino, string placeholderPesquisa)
            : base(titulo, $"Clique em {(feminino ? "uma" : "um")} {singular} da lista para ver ou alterar os dados. " +
                           $"Para cadastrar, use \"+ {(feminino ? "Nova" : "Novo")} {singular}\".")
        {
            _singular = singular;
            _feminino = feminino;

            BtnNovo = Botao($"+ {(feminino ? "Nova" : "Novo")} {singular}", true, (_, _) => ModoNovo(), 180);
            AcaoTopo(BtnNovo);

            TxtPesquisa = CaixaBusca(placeholderPesquisa);
            Filtros = Linha(Campo("Pesquisar", TxtPesquisa, 340));
            AdicionarTopo(Filtros);
            Espaco(4);

            Painel = new PainelEdicao("");
            Painel.Botoes(BtnSalvar, BtnCancelar);
            BtnSalvar.Click += (_, _) => Salvar();
            BtnCancelar.Click += (_, _) => Cancelar();

            Tabela.AutoGenerateColumns = false;
            Tabela.CellClick += (_, e) =>
            {
                if (e.RowIndex >= 0 && Tabela.Rows[e.RowIndex].DataBoundItem is T item) ModoEdicao(item);
            };
            Tabela.SelectionChanged += (_, _) =>
            {
                if (!_carregando && Tabela.Focused && Tabela.SelectedRows.Count > 0 && Tabela.CurrentRow?.DataBoundItem is T item)
                    ModoEdicao(item);
            };
            Tabela.KeyDown += (_, e) =>
            {
                if (e.KeyCode == Keys.Enter && Selecionado != null && !Painel.SomenteLeitura)
                {
                    e.Handled = true;
                    Painel.FocarPrimeiro();
                }
            };
            // o DataGridView seleciona a 1ª linha sozinho ao aparecer; sem item em edição, nada fica destacado
            Tabela.DataBindingComplete += (_, _) => { if (Selecionado == null && !Tabela.Focused) Tabela.ClearSelection(); };
            Tabela.VisibleChanged += (_, _) => { if (Selecionado == null) Tabela.ClearSelection(); };
            Tema.TextoVazio(Tabela, $"Nenhum{(feminino ? "a" : "")} {singular} encontrad{(feminino ? "a" : "o")}.");
            LigarBuscaALista(TxtPesquisa, Tabela);

            TxtPesquisa.TextChanged += (_, _) => { _tmrPesquisa.Stop(); _tmrPesquisa.Start(); };
            _tmrPesquisa.Tick += (_, _) => { _tmrPesquisa.Stop(); Filtrar(); };

            Load += (_, _) =>
            {
                Filtros.Controls.Add(LblContador);
                AntesDeCarregar();
                Recarregar();
                ModoNovo();
            };
        }

        /// <summary>Encaixa o formulário e a lista na tela (chamar no fim do construtor da tela).</summary>
        protected void Montar()
        {
            AdicionarLateral(Painel);
            AdicionarCorpo(Tabela);
        }

        // ------------------------------------------------------------------ o que cada tela define
        protected abstract List<T> Listar();
        protected abstract int Id(T item);
        /// <summary>Limpa os campos para um novo cadastro.</summary>
        protected abstract void Limpar();
        /// <summary>Preenche os campos com o item selecionado.</summary>
        protected abstract void Preencher(T item);
        /// <summary>Valida e monta o objeto a partir dos campos (null = erro já mostrado).</summary>
        protected abstract T? LerFormulario();
        /// <summary>Grava no banco (o DAO preenche o id quando é novo).</summary>
        protected abstract void Gravar(T item, bool novo);
        /// <summary>Carrega listas auxiliares (combos) antes da primeira pesquisa.</summary>
        protected virtual void AntesDeCarregar() { }

        // ------------------------------------------------------------------ lista
        protected string Artigo => _feminino ? "a" : "o";

        /// <summary>Recarrega a lista e devolve o item selecionado (ou null se não estiver na lista).</summary>
        protected T? Recarregar(int? selecionarId = null)
        {
            try
            {
                _carregando = true;
                var lista = Listar();
                Tabela.DataSource = lista;
                var plural = _singular.EndsWith("r") ? _singular + "es" : _singular + "s";
                LblContador.Text = lista.Count == 1 ? $"1 {_singular}" : $"{lista.Count} {plural}";
                Tabela.CurrentCell = null;
                Tabela.ClearSelection();

                if (selecionarId != null)
                    foreach (DataGridViewRow linha in Tabela.Rows)
                        if (linha.DataBoundItem is T item && Id(item) == selecionarId)
                        {
                            Tabela.CurrentCell = linha.Cells.Cast<DataGridViewCell>().First(c => c.Visible);
                            linha.Selected = true;
                            return item;
                        }
            }
            catch (Exception ex)
            {
                Erro(Validacao.MensagemErro(ex));
            }
            finally
            {
                _carregando = false;
            }
            return null;
        }

        /// <summary>Aplica os filtros mantendo o item em edição selecionado.</summary>
        protected void Filtrar() => Recarregar(Selecionado == null ? null : Id(Selecionado));

        // ------------------------------------------------------------------ formulário
        protected virtual void ModoNovo()
        {
            Selecionado = null;
            Painel.Titulo.Text = $"{(_feminino ? "Nova" : "Novo")} {_singular}";
            Painel.Dica.Text = "Preencha os dados e clique em Salvar.\nCampos com * são obrigatórios.";
            Limpar();
            Tabela.ClearSelection();
            Painel.FocarPrimeiro();
        }

        protected virtual void ModoEdicao(T item)
        {
            Selecionado = item;
            Painel.Titulo.Text = $"Editar {_singular}";
            Painel.Dica.Text = "Altere o que precisar e clique em Salvar.";
            Preencher(item);
        }

        protected void Cancelar()
        {
            if (Selecionado != null) ModoEdicao(Selecionado);
            else ModoNovo();
        }

        protected void Salvar()
        {
            if (Painel.SomenteLeitura) return;
            var item = LerFormulario();
            if (item == null) return;
            try
            {
                Gravar(item, Selecionado == null);
                var salvo = Recarregar(Id(item));
                if (salvo != null) ModoEdicao(salvo);
                else ModoNovo();   // salvo, mas fora do filtro atual
                var nome = char.ToUpper(_singular[0]) + _singular[1..];
                Sucesso($"{nome} salv{Artigo} com sucesso.");
            }
            catch (Exception ex)
            {
                Erro(Validacao.MensagemErro(ex));
            }
        }

        /// <summary>Recarrega após ativar/inativar e volta para o item (ou para "novo" se ele sumiu do filtro).</summary>
        protected void AtualizarDepoisDe(int id, string mensagem)
        {
            var item = Recarregar(id);
            if (item != null) ModoEdicao(item); else ModoNovo();
            Sucesso(mensagem);
        }

        protected override bool Atalho(Keys tecla)
        {
            switch (tecla)
            {
                case Keys.Control | Keys.S: Salvar(); return true;
                case Keys.Control | Keys.N when BtnNovo.Visible: ModoNovo(); return true;
                case Keys.Control | Keys.F: TxtPesquisa.Focus(); TxtPesquisa.SelectAll(); return true;
                case Keys.Escape: Cancelar(); return true;
                default: return false;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _tmrPesquisa.Dispose();
            base.Dispose(disposing);
        }
    }
}
