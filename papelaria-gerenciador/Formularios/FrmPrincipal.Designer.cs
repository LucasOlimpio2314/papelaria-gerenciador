namespace papelaria_gerenciador.Formularios
{
    partial class FrmPrincipal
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
            flpMenu = new FlowLayoutPanel();
            pnlUsuario = new Panel();
            btnSair = new Button();
            btnTrocarUsuario = new Button();
            lblPerfil = new Label();
            lblUsuario = new Label();
            pnlMarca = new Panel();
            lblVersao = new Label();
            lblSistema = new Label();
            pnlConteudo = new Panel();
            pnlLateral.SuspendLayout();
            pnlUsuario.SuspendLayout();
            pnlMarca.SuspendLayout();
            SuspendLayout();
            //
            // pnlLateral
            //
            pnlLateral.BackColor = Color.White;
            pnlLateral.Controls.Add(flpMenu);
            pnlLateral.Controls.Add(pnlUsuario);
            pnlLateral.Controls.Add(pnlMarca);
            pnlLateral.Dock = DockStyle.Left;
            pnlLateral.Location = new Point(0, 0);
            pnlLateral.Name = "pnlLateral";
            pnlLateral.Size = new Size(240, 661);
            pnlLateral.TabIndex = 0;
            pnlLateral.Paint += PnlLateral_Paint;
            //
            // flpMenu
            //
            flpMenu.AutoScroll = true;
            flpMenu.BackColor = Color.White;
            flpMenu.Dock = DockStyle.Fill;
            flpMenu.FlowDirection = FlowDirection.TopDown;
            flpMenu.Location = new Point(0, 72);
            flpMenu.Name = "flpMenu";
            flpMenu.Padding = new Padding(0, 4, 0, 8);
            flpMenu.Size = new Size(239, 477);
            flpMenu.TabIndex = 1;
            flpMenu.WrapContents = false;
            //
            // pnlUsuario
            //
            pnlUsuario.Controls.Add(btnSair);
            pnlUsuario.Controls.Add(btnTrocarUsuario);
            pnlUsuario.Controls.Add(lblPerfil);
            pnlUsuario.Controls.Add(lblUsuario);
            pnlUsuario.Dock = DockStyle.Bottom;
            pnlUsuario.Location = new Point(0, 549);
            pnlUsuario.Name = "pnlUsuario";
            pnlUsuario.Size = new Size(239, 112);
            pnlUsuario.TabIndex = 2;
            pnlUsuario.Paint += PnlUsuario_Paint;
            //
            // btnSair
            //
            btnSair.Location = new Point(126, 62);
            btnSair.Name = "btnSair";
            btnSair.Size = new Size(92, 32);
            btnSair.TabIndex = 3;
            btnSair.Text = "Sair";
            btnSair.Click += BtnSair_Click;
            //
            // btnTrocarUsuario
            //
            btnTrocarUsuario.Location = new Point(20, 62);
            btnTrocarUsuario.Name = "btnTrocarUsuario";
            btnTrocarUsuario.Size = new Size(100, 32);
            btnTrocarUsuario.TabIndex = 2;
            btnTrocarUsuario.Text = "Trocar usuário";
            btnTrocarUsuario.Click += BtnTrocarUsuario_Click;
            //
            // lblPerfil
            //
            lblPerfil.AutoEllipsis = true;
            lblPerfil.ForeColor = Color.FromArgb(107, 114, 128);
            lblPerfil.Location = new Point(20, 36);
            lblPerfil.Name = "lblPerfil";
            lblPerfil.Size = new Size(200, 18);
            lblPerfil.TabIndex = 1;
            lblPerfil.Text = "Perfil";
            //
            // lblUsuario
            //
            lblUsuario.AutoEllipsis = true;
            lblUsuario.Font = new Font("Segoe UI Semibold", 9.75F);
            lblUsuario.ForeColor = Color.FromArgb(17, 24, 39);
            lblUsuario.Location = new Point(20, 14);
            lblUsuario.Name = "lblUsuario";
            lblUsuario.Size = new Size(200, 20);
            lblUsuario.TabIndex = 0;
            lblUsuario.Text = "Usuário";
            //
            // pnlMarca
            //
            pnlMarca.Controls.Add(lblVersao);
            pnlMarca.Controls.Add(lblSistema);
            pnlMarca.Dock = DockStyle.Top;
            pnlMarca.Location = new Point(0, 0);
            pnlMarca.Name = "pnlMarca";
            pnlMarca.Size = new Size(239, 72);
            pnlMarca.TabIndex = 0;
            //
            // lblVersao
            //
            lblVersao.AutoSize = true;
            lblVersao.Font = new Font("Segoe UI", 8.25F);
            lblVersao.ForeColor = Color.FromArgb(107, 114, 128);
            lblVersao.Location = new Point(22, 44);
            lblVersao.Name = "lblVersao";
            lblVersao.Size = new Size(36, 13);
            lblVersao.TabIndex = 1;
            lblVersao.Text = "v0.0.0";
            //
            // lblSistema
            //
            lblSistema.AutoSize = true;
            lblSistema.Font = new Font("Segoe UI Semibold", 14F);
            lblSistema.ForeColor = Color.FromArgb(17, 24, 39);
            lblSistema.Location = new Point(19, 16);
            lblSistema.Name = "lblSistema";
            lblSistema.Size = new Size(92, 25);
            lblSistema.TabIndex = 0;
            lblSistema.Text = "Papelaria";
            //
            // pnlConteudo
            //
            pnlConteudo.BackColor = Color.FromArgb(248, 250, 252);
            pnlConteudo.Dock = DockStyle.Fill;
            pnlConteudo.Location = new Point(240, 0);
            pnlConteudo.Name = "pnlConteudo";
            pnlConteudo.Size = new Size(944, 661);
            pnlConteudo.TabIndex = 1;
            //
            // FrmPrincipal
            //
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            BackColor = Color.FromArgb(248, 250, 252);
            ClientSize = new Size(1184, 661);
            Controls.Add(pnlConteudo);
            Controls.Add(pnlLateral);
            Font = new Font("Segoe UI", 9F);
            KeyPreview = true;
            MinimumSize = new Size(1100, 680);
            Name = "FrmPrincipal";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Gerenciador de Papelaria";
            WindowState = FormWindowState.Maximized;
            FormClosing += FrmPrincipal_FormClosing;
            pnlLateral.ResumeLayout(false);
            pnlUsuario.ResumeLayout(false);
            pnlMarca.ResumeLayout(false);
            pnlMarca.PerformLayout();
            ResumeLayout(false);
        }

        #endregion

        private Panel pnlLateral;
        private Panel pnlMarca;
        private Label lblSistema;
        private Label lblVersao;
        private FlowLayoutPanel flpMenu;
        private Panel pnlUsuario;
        private Label lblUsuario;
        private Label lblPerfil;
        private Button btnTrocarUsuario;
        private Button btnSair;
        private Panel pnlConteudo;
    }
}
