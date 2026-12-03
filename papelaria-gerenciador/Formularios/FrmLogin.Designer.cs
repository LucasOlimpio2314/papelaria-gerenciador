namespace papelaria_gerenciador.Formularios
{
    partial class FrmLogin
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

        #region Windows Form Designer generated code

        private void InitializeComponent()
        {
            pnlLateral = new Panel();
            lblVersao = new Label();
            lblSubtitulo = new Label();
            lblSistema = new Label();
            lblBemVindo = new Label();
            lblInstrucao = new Label();
            lblUsuario = new Label();
            txtUsuario = new TextBox();
            lblSenha = new Label();
            txtSenha = new TextBox();
            chkMostrarSenha = new CheckBox();
            lblErro = new Label();
            btnEntrar = new Button();
            btnSair = new Button();
            pnlLateral.SuspendLayout();
            SuspendLayout();
            //
            // pnlLateral
            //
            pnlLateral.BackColor = Color.FromArgb(15, 23, 42);
            pnlLateral.Controls.Add(lblVersao);
            pnlLateral.Controls.Add(lblSubtitulo);
            pnlLateral.Controls.Add(lblSistema);
            pnlLateral.Dock = DockStyle.Left;
            pnlLateral.Location = new Point(0, 0);
            pnlLateral.Name = "pnlLateral";
            pnlLateral.Size = new Size(300, 400);
            pnlLateral.TabIndex = 0;
            //
            // lblVersao
            //
            lblVersao.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            lblVersao.AutoSize = true;
            lblVersao.Font = new Font("Segoe UI", 9F);
            lblVersao.ForeColor = Color.FromArgb(148, 163, 184);
            lblVersao.Location = new Point(30, 360);
            lblVersao.Name = "lblVersao";
            lblVersao.Size = new Size(70, 15);
            lblVersao.TabIndex = 2;
            lblVersao.Text = "Versão 0.0.0";
            //
            // lblSubtitulo
            //
            lblSubtitulo.Font = new Font("Segoe UI", 10F);
            lblSubtitulo.ForeColor = Color.FromArgb(148, 163, 184);
            lblSubtitulo.Location = new Point(30, 170);
            lblSubtitulo.Name = "lblSubtitulo";
            lblSubtitulo.Size = new Size(240, 60);
            lblSubtitulo.TabIndex = 1;
            lblSubtitulo.Text = "Estoque, vendas, clientes e fornecedores em um só lugar.";
            //
            // lblSistema
            //
            lblSistema.Font = new Font("Segoe UI", 20F, FontStyle.Bold);
            lblSistema.ForeColor = Color.White;
            lblSistema.Location = new Point(26, 70);
            lblSistema.Name = "lblSistema";
            lblSistema.Size = new Size(250, 95);
            lblSistema.TabIndex = 0;
            lblSistema.Text = "Gerenciador de Papelaria";
            //
            // lblBemVindo
            //
            lblBemVindo.AutoSize = true;
            lblBemVindo.Font = new Font("Segoe UI Semibold", 17F);
            lblBemVindo.ForeColor = Color.FromArgb(17, 24, 39);
            lblBemVindo.Location = new Point(340, 40);
            lblBemVindo.Name = "lblBemVindo";
            lblBemVindo.Size = new Size(68, 30);
            lblBemVindo.TabIndex = 1;
            lblBemVindo.Text = "Entrar";
            //
            // lblInstrucao
            //
            lblInstrucao.AutoSize = true;
            lblInstrucao.ForeColor = Color.DimGray;
            lblInstrucao.Location = new Point(342, 74);
            lblInstrucao.Name = "lblInstrucao";
            lblInstrucao.Size = new Size(197, 15);
            lblInstrucao.TabIndex = 2;
            lblInstrucao.Text = "Informe seu usuário e senha de acesso.";
            //
            // lblUsuario
            //
            lblUsuario.AutoSize = true;
            lblUsuario.Location = new Point(342, 114);
            lblUsuario.Name = "lblUsuario";
            lblUsuario.Size = new Size(47, 15);
            lblUsuario.TabIndex = 3;
            lblUsuario.Text = "Usuário";
            //
            // txtUsuario
            //
            txtUsuario.Font = new Font("Segoe UI", 11F);
            txtUsuario.Location = new Point(342, 134);
            txtUsuario.MaxLength = 40;
            txtUsuario.Name = "txtUsuario";
            txtUsuario.Size = new Size(260, 27);
            txtUsuario.TabIndex = 0;
            //
            // lblSenha
            //
            lblSenha.AutoSize = true;
            lblSenha.Location = new Point(342, 174);
            lblSenha.Name = "lblSenha";
            lblSenha.Size = new Size(39, 15);
            lblSenha.TabIndex = 5;
            lblSenha.Text = "Senha";
            //
            // txtSenha
            //
            txtSenha.Font = new Font("Segoe UI", 11F);
            txtSenha.Location = new Point(342, 194);
            txtSenha.MaxLength = 100;
            txtSenha.Name = "txtSenha";
            txtSenha.Size = new Size(260, 27);
            txtSenha.TabIndex = 1;
            txtSenha.UseSystemPasswordChar = true;
            //
            // chkMostrarSenha
            //
            chkMostrarSenha.AutoSize = true;
            chkMostrarSenha.ForeColor = Color.DimGray;
            chkMostrarSenha.Location = new Point(342, 228);
            chkMostrarSenha.Name = "chkMostrarSenha";
            chkMostrarSenha.Size = new Size(101, 19);
            chkMostrarSenha.TabIndex = 2;
            chkMostrarSenha.Text = "Mostrar senha";
            chkMostrarSenha.UseVisualStyleBackColor = true;
            chkMostrarSenha.CheckedChanged += ChkMostrarSenha_CheckedChanged;
            //
            // lblErro
            //
            lblErro.ForeColor = Color.FromArgb(220, 38, 38);
            lblErro.Location = new Point(342, 254);
            lblErro.Name = "lblErro";
            lblErro.Size = new Size(260, 36);
            lblErro.TabIndex = 8;
            //
            // btnEntrar
            //
            btnEntrar.BackColor = Color.FromArgb(37, 99, 235);
            btnEntrar.Cursor = Cursors.Hand;
            btnEntrar.FlatAppearance.BorderSize = 0;
            btnEntrar.FlatStyle = FlatStyle.Flat;
            btnEntrar.Font = new Font("Segoe UI Semibold", 10F);
            btnEntrar.ForeColor = Color.White;
            btnEntrar.Location = new Point(342, 296);
            btnEntrar.Name = "btnEntrar";
            btnEntrar.Size = new Size(260, 38);
            btnEntrar.TabIndex = 3;
            btnEntrar.Text = "Entrar";
            btnEntrar.UseVisualStyleBackColor = false;
            btnEntrar.Click += BtnEntrar_Click;
            //
            // btnSair
            //
            btnSair.Cursor = Cursors.Hand;
            btnSair.FlatAppearance.BorderColor = Color.Silver;
            btnSair.FlatStyle = FlatStyle.Flat;
            btnSair.ForeColor = Color.DimGray;
            btnSair.Location = new Point(342, 342);
            btnSair.Name = "btnSair";
            btnSair.Size = new Size(260, 30);
            btnSair.TabIndex = 4;
            btnSair.Text = "Sair";
            btnSair.UseVisualStyleBackColor = true;
            btnSair.Click += BtnSair_Click;
            //
            // FrmLogin
            //
            AcceptButton = btnEntrar;
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.White;
            CancelButton = btnSair;
            ClientSize = new Size(640, 400);
            Controls.Add(btnSair);
            Controls.Add(btnEntrar);
            Controls.Add(lblErro);
            Controls.Add(chkMostrarSenha);
            Controls.Add(txtSenha);
            Controls.Add(lblSenha);
            Controls.Add(txtUsuario);
            Controls.Add(lblUsuario);
            Controls.Add(lblInstrucao);
            Controls.Add(lblBemVindo);
            Controls.Add(pnlLateral);
            Font = new Font("Segoe UI", 9F);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "FrmLogin";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Gerenciador de Papelaria - Login";
            pnlLateral.ResumeLayout(false);
            pnlLateral.PerformLayout();
            ResumeLayout(false);
            PerformLayout();
        }

        #endregion

        private Panel pnlLateral;
        private Label lblVersao;
        private Label lblSubtitulo;
        private Label lblSistema;
        private Label lblBemVindo;
        private Label lblInstrucao;
        private Label lblUsuario;
        private TextBox txtUsuario;
        private Label lblSenha;
        private TextBox txtSenha;
        private CheckBox chkMostrarSenha;
        private Label lblErro;
        private Button btnEntrar;
        private Button btnSair;
    }
}
