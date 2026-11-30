
namespace ClienteMensageiro
{
    partial class FrmChat
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();

            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.tabConversas = new System.Windows.Forms.TabControl();
            this.btnNovaConversa = new System.Windows.Forms.Button();
            this.txtMensagem = new System.Windows.Forms.TextBox();
            this.btnEnviar = new System.Windows.Forms.Button();
            this.btnAnexar = new System.Windows.Forms.Button();
            this.btnSair = new System.Windows.Forms.Button();

            this.SuspendLayout();

            // Formulário
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1000, 650);
            this.MinimumSize = new System.Drawing.Size(750, 450);
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.Name = "FrmChat";
            this.Text = "Mensageiro";
            this.BackColor = System.Drawing.Color.White;

            // Botão de contatos
            this.btnNovaConversa.Location = new System.Drawing.Point(65, 18);
            this.btnNovaConversa.Size = new System.Drawing.Size(150, 34);
            this.btnNovaConversa.Name = "btnNovaConversa";
            this.btnNovaConversa.Text = "Contatos ▼";
            this.btnNovaConversa.UseVisualStyleBackColor = true;
            this.btnNovaConversa.Click += new System.EventHandler(this.btnNovaConversa_Click);

            // Abas
            this.tabConversas.Location = new System.Drawing.Point(20, 65);
            this.tabConversas.Size = new System.Drawing.Size(960, 510);
            this.tabConversas.Anchor =
                System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Left |
                System.Windows.Forms.AnchorStyles.Right;

            this.tabConversas.Name = "tabConversas";

            // Campo de mensagem
            this.txtMensagem.Location = new System.Drawing.Point(20, 590);
            this.txtMensagem.Size = new System.Drawing.Size(690, 30);
            this.txtMensagem.Anchor =
                System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Left |
                System.Windows.Forms.AnchorStyles.Right;

            this.txtMensagem.Name = "txtMensagem";

            // Botão enviar
            this.btnEnviar.Location = new System.Drawing.Point(725, 585);
            this.btnEnviar.Size = new System.Drawing.Size(110, 38);
            this.btnEnviar.Anchor =
                System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Right;

            this.btnEnviar.Name = "btnEnviar";
            this.btnEnviar.Text = "ENVIAR";
            this.btnEnviar.UseVisualStyleBackColor = true;
            this.btnEnviar.Click += new System.EventHandler(this.btnEnviar_Click);

            // Botão anexar
            this.btnAnexar.Location = new System.Drawing.Point(845, 585);
            this.btnAnexar.Size = new System.Drawing.Size(135, 38);
            this.btnAnexar.Anchor =
                System.Windows.Forms.AnchorStyles.Bottom |
                System.Windows.Forms.AnchorStyles.Right;

            this.btnAnexar.Name = "btnAnexar";
            this.btnAnexar.Text = "ANEXAR";
            this.btnAnexar.UseVisualStyleBackColor = true;
            this.btnAnexar.Click += new System.EventHandler(this.btnAnexar_Click);

            // Botão sair
            this.btnSair.Location = new System.Drawing.Point(879, 17);
            this.btnSair.Size = new System.Drawing.Size(101, 35);
            this.btnSair.Anchor =
                System.Windows.Forms.AnchorStyles.Top |
                System.Windows.Forms.AnchorStyles.Right;

            this.btnSair.Name = "btnSair";
            this.btnSair.Text = "SAIR";
            this.btnSair.UseVisualStyleBackColor = true;
            this.btnSair.Click += new System.EventHandler(this.btnSair_Click);

            // Adicionar controles
            this.Controls.Add(this.btnSair);
            this.Controls.Add(this.btnAnexar);
            this.Controls.Add(this.btnEnviar);
            this.Controls.Add(this.txtMensagem);
            this.Controls.Add(this.tabConversas);
            this.Controls.Add(this.btnNovaConversa);

            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private System.Windows.Forms.TabControl tabConversas;
        private System.Windows.Forms.Button btnNovaConversa;
        private System.Windows.Forms.TextBox txtMensagem;
        private System.Windows.Forms.Button btnEnviar;
        private System.Windows.Forms.Button btnAnexar;
        private System.Windows.Forms.Button btnSair;
    }
}
