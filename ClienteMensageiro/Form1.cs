using System;
using System.IO;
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
            cboCanal.Location = new System.Drawing.Point(41, 67);
            cboCanal.Size = new System.Drawing.Size(306, 28);
            Controls.Add(cboCanal);

            temporizador = new Timer();
            temporizador.Interval = 300;
            temporizador.Tick += Temporizador_Tick;
            FormClosed += (s, e) => { temporizador.Dispose(); LiberarCanal(); };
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
