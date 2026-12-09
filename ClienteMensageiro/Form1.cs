using System;
using System.IO;
using System.Drawing;
using System.Windows.Forms;
using ComunicacaoCompartilhada;

namespace ClienteMensageiro
{
    public partial class FrmLogin : Form
    {
        private ICanalDeComunicacao canal;
        private readonly Timer temporizador;
        private readonly ComboBox cboCanal = new ComboBox();
        private DateTime inicioLogin;

        public FrmLogin()
        {
            InitializeComponent();

            cboCanal.DropDownStyle = ComboBoxStyle.DropDownList;
            cboCanal.Items.AddRange(new object[] { "Pasta compartilhada", "TCP" });
            cboCanal.SelectedIndex = 0;
            MontarVisual();

            temporizador = new Timer();
            temporizador.Interval = 300;
            temporizador.Tick += Temporizador_Tick;
            FormClosed += (s, e) => { temporizador.Dispose(); LiberarCanal(); };
        }

        private void MontarVisual()
        {
            Color azul = Color.FromArgb(29, 161, 242);
            Color texto = Color.FromArgb(29, 49, 65);
            BackColor = Color.FromArgb(210, 238, 255);
            ClientSize = new Size(520, 510);
            Font = new Font("Segoe UI", 10F);

            var topo = new Panel { Dock = DockStyle.Top, Height = 62, BackColor = azul };
            var marca = new Label
            {
                Text = "Mensageiro IF", Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                ForeColor = Color.White, Location = new Point(24, 14), AutoSize = true
            };
            topo.Controls.Add(marca);
            Controls.Add(topo);

            var cartao = new Panel
            {
                Location = new Point(34, 82), Size = new Size(452, 400),
                BackColor = Color.White
            };
            Controls.Add(cartao);
            var icone = new Label
            {
                Location = new Point(192, 16), Size = new Size(68, 52),
                Text = "...", TextAlign = ContentAlignment.MiddleCenter,
                BackColor = Color.FromArgb(210, 238, 255), ForeColor = Color.FromArgb(0, 112, 184),
                Font = new Font("Segoe UI", 25F, FontStyle.Bold)
            };
            cartao.Controls.Add(icone);
            lblTitulo.AutoSize = false;
            lblTitulo.Text = "Bem-vindo!";
            lblTitulo.Font = new Font("Segoe UI", 21F, FontStyle.Bold);
            lblTitulo.ForeColor = texto;
            lblTitulo.Location = new Point(20, 72);
            lblTitulo.Size = new Size(412, 40);
            lblTitulo.TextAlign = ContentAlignment.MiddleCenter;
            cartao.Controls.Add(lblTitulo);

            var subtitulo = new Label
            {
                Text = "Entre para começar a conversar", ForeColor = Color.DimGray,
                Location = new Point(20, 116), Size = new Size(412, 26),
                TextAlign = ContentAlignment.MiddleCenter
            };
            cartao.Controls.Add(subtitulo);

            lblApelido.Text = "Apelido";
            lblApelido.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            lblApelido.ForeColor = texto;
            lblApelido.Location = new Point(30, 158);
            cartao.Controls.Add(lblApelido);
            txtApelido.Font = new Font("Segoe UI", 12F);
            txtApelido.Location = new Point(30, 184);
            txtApelido.Size = new Size(392, 30);
            txtApelido.TabIndex = 0;
            cartao.Controls.Add(txtApelido);

            var lblCanal = new Label
            {
                Text = "Canal de comunicação", AutoSize = true, ForeColor = texto,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Location = new Point(30, 226)
            };
            cartao.Controls.Add(lblCanal);
            cboCanal.Font = new Font("Segoe UI", 11F);
            cboCanal.Location = new Point(30, 252);
            cboCanal.Size = new Size(392, 30);
            cboCanal.TabIndex = 1;
            cartao.Controls.Add(cboCanal);

            btnEntrar.Location = new Point(30, 305);
            btnEntrar.Size = new Size(392, 48);
            btnEntrar.BackColor = Color.FromArgb(0, 112, 184);
            btnEntrar.ForeColor = Color.White;
            btnEntrar.FlatStyle = FlatStyle.Flat;
            btnEntrar.FlatAppearance.BorderSize = 0;
            btnEntrar.Font = new Font("Segoe UI", 13F, FontStyle.Bold);
            btnEntrar.Cursor = Cursors.Hand;
            btnEntrar.TabIndex = 2;
            cartao.Controls.Add(btnEntrar);
            AcceptButton = btnEntrar;

            var rodape = new Label
            {
                Text = "Projeto didático  |  IFSP Cubatão",
                ForeColor = Color.DimGray, Location = new Point(20, 365),
                Size = new Size(412, 25), TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 9F)
            };
            cartao.Controls.Add(rodape);
            ActiveControl = txtApelido;
        }

        private void FrmLogin_Load(object sender, EventArgs e) { }

        private void btnEntrar_Click(object sender, EventArgs e)
        {
            string apelido = txtApelido.Text.Trim();
            if (string.IsNullOrWhiteSpace(apelido) || apelido.Contains("|") ||
                apelido.Contains("%") || apelido.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
            {
                MessageBox.Show("Digite um apelido válido.");
                return;
            }

            try
            {
                LiberarCanal();
                if (cboCanal.SelectedIndex == 1)
                    canal = new CanalTcpCliente(ConfiguracaoCanal.EnderecoServidor, 5000);
                else
                    canal = new CanalArquivoCliente(ConfiguracaoCanal.PastaCompartilhada);

                canal.Enviar("LOGIN|" + apelido);
                btnEntrar.Text = "Conectando...";
                btnEntrar.Enabled = false;
                txtApelido.Enabled = false;
                cboCanal.Enabled = false;
                inicioLogin = DateTime.Now;
                temporizador.Start();
            }
            catch (Exception erro)
            {
                FalhaLogin("Não foi possível conectar: " + erro.Message);
            }
        }

        private void Temporizador_Tick(object sender, EventArgs e)
        {
            try
            {
                string resposta = canal.Receber();
                if (resposta == null)
                {
                    if ((DateTime.Now - inicioLogin).TotalSeconds > 10)
                    {
                        try { canal.Enviar("SAIR|" + txtApelido.Text.Trim()); } catch { }
                        FalhaLogin("O servidor não respondeu.");
                    }
                    return;
                }

                temporizador.Stop();
                if (!resposta.StartsWith("OK|LOGIN|"))
                {
                    FalhaLogin(resposta);
                    return;
                }

                string apelido = resposta.Substring("OK|LOGIN|".Length);
                FrmChat chat = new FrmChat(apelido, canal);
                canal = null;
                Hide();
                using (chat) chat.ShowDialog();
                Close();
            }
            catch (Exception erro)
            {
                FalhaLogin("Erro no login: " + erro.Message);
            }
        }

        private void FalhaLogin(string mensagem)
        {
            temporizador.Stop();
            LiberarCanal();
            btnEntrar.Text = "Entrar";
            btnEntrar.Enabled = true;
            txtApelido.Enabled = true;
            cboCanal.Enabled = true;
            MessageBox.Show(mensagem, "Erro no login");
        }

        private void LiberarCanal()
        {
            IDisposable recurso = canal as IDisposable;
            if (recurso != null) recurso.Dispose();
            canal = null;
        }
    }
}
