namespace papelaria_gerenciador.Formularios
{
    partial class UcDashboard
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        private void InitializeComponent()
        {
            pnlCabecalho = new Panel();
            lblMensagem = new Label();
            btnAtualizar = new Button();
            lblData = new Label();
            lblTitulo = new Label();
            flpCartoes = new FlowLayoutPanel();
            tlpListas = new TableLayoutPanel();
            pnlEstoque = new Panel();
            lblEstoqueVazio = new Label();
            dgvEstoqueBaixo = new DataGridView();
            lblTituloEstoque = new Label();
            pnlVendas = new Panel();
            lblVendasVazio = new Label();
            dgvUltimasVendas = new DataGridView();
            lblTituloVendas = new Label();
            pnlCabecalho.SuspendLayout();
            tlpListas.SuspendLayout();
            pnlEstoque.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvEstoqueBaixo).BeginInit();
            pnlVendas.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)dgvUltimasVendas).BeginInit();
            SuspendLayout();
            //
            // pnlCabecalho
            //
            pnlCabecalho.Controls.Add(lblMensagem);
            pnlCabecalho.Controls.Add(btnAtualizar);
            pnlCabecalho.Controls.Add(lblData);
            pnlCabecalho.Controls.Add(lblTitulo);
            pnlCabecalho.Dock = DockStyle.Top;
            pnlCabecalho.Location = new Point(24, 16);
            pnlCabecalho.Name = "pnlCabecalho";
            pnlCabecalho.Size = new Size(852, 70);
            pnlCabecalho.TabIndex = 0;
            //
            // lblMensagem
            //
            lblMensagem.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblMensagem.ForeColor = Color.FromArgb(107, 114, 128);
            lblMensagem.Location = new Point(452, 18);
            lblMensagem.Name = "lblMensagem";
            lblMensagem.Size = new Size(290, 24);
            lblMensagem.TabIndex = 3;
            lblMensagem.TextAlign = ContentAlignment.MiddleRight;
            //
            // btnAtualizar
            //
            btnAtualizar.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnAtualizar.Location = new Point(752, 14);
            btnAtualizar.Name = "btnAtualizar";
            btnAtualizar.Size = new Size(100, 32);
            btnAtualizar.TabIndex = 2;
            btnAtualizar.Text = "Atualizar";
            btnAtualizar.Click += BtnAtualizar_Click;
            //
            // lblData
            //
            lblData.AutoSize = true;
            lblData.ForeColor = Color.FromArgb(107, 114, 128);
            lblData.Location = new Point(2, 42);
            lblData.Name = "lblData";
            lblData.Size = new Size(30, 15);
            lblData.TabIndex = 1;
            lblData.Text = "data";
            //
            // lblTitulo
            //
            lblTitulo.AutoSize = true;
            lblTitulo.Font = new Font("Segoe UI Semibold", 17F);
            lblTitulo.ForeColor = Color.FromArgb(17, 24, 39);
            lblTitulo.Location = new Point(0, 6);
            lblTitulo.Name = "lblTitulo";
            lblTitulo.Size = new Size(64, 32);
            lblTitulo.TabIndex = 0;
            lblTitulo.Text = "Olá";
            //
            // flpCartoes
            //
            flpCartoes.Dock = DockStyle.Top;
            flpCartoes.Location = new Point(24, 86);
            flpCartoes.Name = "flpCartoes";
            flpCartoes.Padding = new Padding(0, 0, 0, 16);
            flpCartoes.Size = new Size(852, 116);
            flpCartoes.TabIndex = 1;
            flpCartoes.WrapContents = false;
            //
            // tlpListas
            //
            tlpListas.ColumnCount = 2;
            tlpListas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42F));
            tlpListas.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58F));
            tlpListas.Controls.Add(pnlEstoque, 0, 0);
            tlpListas.Controls.Add(pnlVendas, 1, 0);
            tlpListas.Dock = DockStyle.Fill;
            tlpListas.Location = new Point(24, 202);
            tlpListas.Name = "tlpListas";
            tlpListas.RowCount = 1;
            tlpListas.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            tlpListas.Size = new Size(852, 382);
            tlpListas.TabIndex = 2;
            //
            // pnlEstoque
            //
            pnlEstoque.BackColor = Color.White;
            pnlEstoque.Controls.Add(lblEstoqueVazio);
            pnlEstoque.Controls.Add(dgvEstoqueBaixo);
            pnlEstoque.Controls.Add(lblTituloEstoque);
            pnlEstoque.Dock = DockStyle.Fill;
            pnlEstoque.Margin = new Padding(0, 0, 8, 0);
            pnlEstoque.Name = "pnlEstoque";
            pnlEstoque.Padding = new Padding(12, 8, 12, 12);
            pnlEstoque.TabIndex = 0;
            //
            // lblEstoqueVazio
            //
            lblEstoqueVazio.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblEstoqueVazio.ForeColor = Color.FromArgb(107, 114, 128);
            lblEstoqueVazio.Location = new Point(12, 90);
            lblEstoqueVazio.Name = "lblEstoqueVazio";
            lblEstoqueVazio.Size = new Size(330, 40);
            lblEstoqueVazio.TabIndex = 2;
            lblEstoqueVazio.Text = "Nenhum produto com estoque baixo.";
            lblEstoqueVazio.TextAlign = ContentAlignment.MiddleCenter;
            lblEstoqueVazio.Visible = false;
            //
            // dgvEstoqueBaixo
            //
            dgvEstoqueBaixo.Dock = DockStyle.Fill;
            dgvEstoqueBaixo.Name = "dgvEstoqueBaixo";
            dgvEstoqueBaixo.TabIndex = 1;
            dgvEstoqueBaixo.CellFormatting += DgvEstoqueBaixo_CellFormatting;
            //
            // lblTituloEstoque
            //
            lblTituloEstoque.Dock = DockStyle.Top;
            lblTituloEstoque.Font = new Font("Segoe UI Semibold", 12F);
            lblTituloEstoque.ForeColor = Color.FromArgb(17, 24, 39);
            lblTituloEstoque.Name = "lblTituloEstoque";
            lblTituloEstoque.Size = new Size(330, 34);
            lblTituloEstoque.TabIndex = 0;
            lblTituloEstoque.Text = "Produtos com estoque baixo";
            lblTituloEstoque.TextAlign = ContentAlignment.MiddleLeft;
            //
            // pnlVendas
            //
            pnlVendas.BackColor = Color.White;
            pnlVendas.Controls.Add(lblVendasVazio);
            pnlVendas.Controls.Add(dgvUltimasVendas);
            pnlVendas.Controls.Add(lblTituloVendas);
            pnlVendas.Dock = DockStyle.Fill;
            pnlVendas.Margin = new Padding(8, 0, 0, 0);
            pnlVendas.Name = "pnlVendas";
            pnlVendas.Padding = new Padding(12, 8, 12, 12);
            pnlVendas.TabIndex = 1;
            //
            // lblVendasVazio
            //
            lblVendasVazio.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblVendasVazio.ForeColor = Color.FromArgb(107, 114, 128);
            lblVendasVazio.Location = new Point(12, 90);
            lblVendasVazio.Name = "lblVendasVazio";
            lblVendasVazio.Size = new Size(462, 40);
            lblVendasVazio.TabIndex = 2;
            lblVendasVazio.Text = "Nenhuma venda registrada ainda.";
            lblVendasVazio.TextAlign = ContentAlignment.MiddleCenter;
            lblVendasVazio.Visible = false;
            //
            // dgvUltimasVendas
            //
            dgvUltimasVendas.Dock = DockStyle.Fill;
            dgvUltimasVendas.Name = "dgvUltimasVendas";
            dgvUltimasVendas.TabIndex = 1;
            dgvUltimasVendas.CellFormatting += DgvUltimasVendas_CellFormatting;
            //
            // lblTituloVendas
            //
            lblTituloVendas.Dock = DockStyle.Top;
            lblTituloVendas.Font = new Font("Segoe UI Semibold", 12F);
            lblTituloVendas.ForeColor = Color.FromArgb(17, 24, 39);
            lblTituloVendas.Name = "lblTituloVendas";
            lblTituloVendas.Size = new Size(462, 34);
            lblTituloVendas.TabIndex = 0;
            lblTituloVendas.Text = "Últimas vendas";
            lblTituloVendas.TextAlign = ContentAlignment.MiddleLeft;
            //
            // UcDashboard
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(248, 250, 252);
            Controls.Add(tlpListas);
            Controls.Add(flpCartoes);
            Controls.Add(pnlCabecalho);
            Font = new Font("Segoe UI", 9F);
            Name = "UcDashboard";
            Padding = new Padding(24, 16, 24, 24);
            Size = new Size(900, 600);
            Load += UcDashboard_Load;
            pnlCabecalho.ResumeLayout(false);
            pnlCabecalho.PerformLayout();
            tlpListas.ResumeLayout(false);
            pnlEstoque.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvEstoqueBaixo).EndInit();
            pnlVendas.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)dgvUltimasVendas).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlCabecalho;
        private Label lblTitulo;
        private Label lblData;
        private Button btnAtualizar;
        private Label lblMensagem;
        private FlowLayoutPanel flpCartoes;
        private TableLayoutPanel tlpListas;
        private Panel pnlEstoque;
        private Label lblTituloEstoque;
        private DataGridView dgvEstoqueBaixo;
        private Label lblEstoqueVazio;
        private Panel pnlVendas;
        private Label lblTituloVendas;
        private DataGridView dgvUltimasVendas;
        private Label lblVendasVazio;
    }
}
