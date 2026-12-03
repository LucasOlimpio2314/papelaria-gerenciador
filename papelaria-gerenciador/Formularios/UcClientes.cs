using papelaria_gerenciador.DAO;
using papelaria_gerenciador.Dados;
using papelaria_gerenciador.Models;

namespace papelaria_gerenciador.Formularios
{
    /// <summary>Cadastro de clientes (CRUD com pesquisa e inativação).</summary>
    public class UcClientes : TelaCadastro<Cliente>
    {
        private readonly ClienteDAO _dao = new();

        private readonly CheckBox chkInativos = Opcao("Mostrar inativos");
        private readonly TextBox txtNome = new() { MaxLength = 120 };
        private readonly MaskedTextBox mskCpf = new() { Mask = "000.000.000-00", Culture = System.Globalization.CultureInfo.InvariantCulture, TextMaskFormat = MaskFormat.ExcludePromptAndLiterals };
        private readonly TextBox txtTelefone = new() { MaxLength = 20, PlaceholderText = "(11) 99999-9999" };
        private readonly TextBox txtEmail = new() { MaxLength = 120 };
        private readonly TextBox txtEndereco = new() { MaxLength = 150 };
        private readonly TextBox txtCidade = new() { MaxLength = 80 };
        private readonly ComboBox cboUf = Lista(new object[] { "" }.Concat(Validacao.Ufs).ToArray());
        private readonly Label lblInfo = PainelEdicao.Info();
        private readonly Button btnSituacao;

        public UcClientes() : base("Clientes", "cliente", false, "Nome, CPF, telefone, e-mail ou cidade")
        {
            Filtros.Controls.Add(chkInativos);
            chkInativos.CheckedChanged += (_, _) => Filtrar();

            btnSituacao = PainelEdicao.AcaoPerigo("Inativar cliente", (_, _) => AlterarSituacao());
            Painel.Adicionar(
                Campo("Nome completo *", txtNome, PainelEdicao.Inteira),
                Linha(Campo("CPF", mskCpf, PainelEdicao.Meia), Campo("Telefone", txtTelefone, PainelEdicao.Meia)),
                Campo("E-mail", txtEmail, PainelEdicao.Inteira),
                Campo("Endereço", txtEndereco, PainelEdicao.Inteira),
                Linha(Campo("Cidade", txtCidade, 254), Campo("UF", cboUf, 78)),
                lblInfo,
                btnSituacao);

            Tema.AdicionarColuna(Tabela, nameof(Cliente.Nome), "Nome", 180);
            Tema.AdicionarColuna(Tabela, nameof(Cliente.CpfFormatado), "CPF", 90);
            Tema.AdicionarColuna(Tabela, nameof(Cliente.Telefone), "Telefone", 90);
            Tema.AdicionarColuna(Tabela, nameof(Cliente.Email), "E-mail", 150);
            Tema.AdicionarColuna(Tabela, nameof(Cliente.Cidade), "Cidade", 90);
            Tema.AdicionarColuna(Tabela, nameof(Cliente.Situacao), "Situação", 50);
            Tabela.CellFormatting += (_, e) =>
            {
                if (e.RowIndex >= 0 && Tabela.Rows[e.RowIndex].DataBoundItem is Cliente { Ativo: false })
                    e.CellStyle!.ForeColor = Tema.TextoSecundario;
            };
            Montar();
        }

        protected override List<Cliente> Listar() => _dao.Listar(TxtPesquisa.Text, chkInativos.Checked);
        protected override int Id(Cliente c) => c.IdCliente;

        protected override void Limpar()
        {
            foreach (var t in new[] { txtNome, txtTelefone, txtEmail, txtEndereco, txtCidade }) t.Clear();
            mskCpf.Clear();
            cboUf.SelectedItem = "SP";
            lblInfo.Text = "";
            btnSituacao.Visible = false;
        }

        protected override void Preencher(Cliente c)
        {
            txtNome.Text = c.Nome;
            mskCpf.Text = c.Cpf ?? "";
            txtTelefone.Text = c.Telefone;
            txtEmail.Text = c.Email;
            txtEndereco.Text = c.Endereco;
            txtCidade.Text = c.Cidade;
            cboUf.SelectedItem = c.Uf ?? "";
            lblInfo.Text = $"Cliente desde {c.DataCadastro:dd/MM/yyyy}" + (c.Ativo ? "" : "  ·  INATIVO");
            btnSituacao.Visible = true;
            btnSituacao.Text = c.Ativo ? "Inativar cliente" : "Reativar cliente";
            btnSituacao.ForeColor = c.Ativo ? Tema.Vermelho : Tema.Verde;
        }

        protected override Cliente? LerFormulario()
        {
            var nome = txtNome.Text.Trim();
            if (nome.Length < 3) { Erro("Informe o nome do cliente (mínimo 3 letras).", txtNome); return null; }

            var cpf = Validacao.ApenasDigitos(mskCpf.Text);
            if (cpf.Length > 0 && !Validacao.CpfValido(cpf)) { Erro("CPF inválido. Confira os números ou deixe em branco.", mskCpf); return null; }

            var email = Validacao.VazioParaNulo(txtEmail.Text);
            if (email != null && !Validacao.EmailValido(email)) { Erro("E-mail inválido.", txtEmail); return null; }

            return new Cliente
            {
                IdCliente = Selecionado?.IdCliente ?? 0,
                Nome = nome,
                Cpf = cpf.Length == 0 ? null : cpf,
                Email = email,
                Telefone = Validacao.VazioParaNulo(txtTelefone.Text),
                Endereco = Validacao.VazioParaNulo(txtEndereco.Text),
                Cidade = Validacao.VazioParaNulo(txtCidade.Text),
                Uf = Validacao.VazioParaNulo(cboUf.SelectedItem as string),
            };
        }

        protected override void Gravar(Cliente c, bool novo)
        {
            if (novo) _dao.Inserir(c);
            else _dao.Atualizar(c);
        }

        private void AlterarSituacao()
        {
            if (Selecionado is not { } c) return;
            var ativar = !c.Ativo;
            if (!ativar && MessageBox.Show(this,
                    $"Inativar o cliente \"{c.Nome}\"?\nEle deixará de aparecer nas vendas, mas o histórico será mantido.",
                    "Inativar cliente", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                _dao.AlterarSituacao(c.IdCliente, ativar, c.Nome);
                AtualizarDepoisDe(c.IdCliente, ativar ? "Cliente reativado." : "Cliente inativado.");
            }
            catch (Exception ex) { Erro(Validacao.MensagemErro(ex)); }
        }
    }
}
