using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using ComunicacaoCompartilhada;

namespace ClienteMensageiro
{
    public partial class FrmChat : Form
    {
        private const int LimiteArquivo = 5 * 1024 * 1024;
        private readonly string apelido;
        private CanalTcpCliente canalTcp;
        private Timer temporizador;
        private bool aguardandoLista;
        private bool atualizacaoPendente;
        private bool aguardandoUsuarios;
        private bool encerrando;
        private DateTime inicioSolicitacao;
        private string contatoAguardando;

        private readonly Dictionary<string, FlowLayoutPanel> conversas =
            new Dictionary<string, FlowLayoutPanel>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> notificacoesPendentes = new List<string>();
        private readonly ComboBox cboUsuarios = new ComboBox();
        private readonly Button btnNotificacoes = new Button();
        private readonly Button btnConfiguracoes = new Button();
        private readonly Color[] coresBaloes = new Color[]
        {
            Color.FromArgb(210, 238, 255),
            Color.FromArgb(211, 245, 220),
            Color.FromArgb(255, 231, 190),
            Color.FromArgb(239, 222, 255),
            Color.FromArgb(255, 218, 226)
        };
        private int indiceCor;

        private sealed class ContatoItem
        {
            public string Apelido { get; set; }
            public bool Online { get; set; }
            public override string ToString()
            {
                return (Online ? "●  " : "○  ") + Apelido + (Online ? "  (online)" : "  (offline)");
            }
        }

        public FrmChat(string apelido)
        {
            InitializeComponent();
            btnNovaConversa.Text = "Contatos ▼";
            this.apelido = apelido;
            canalTcp = new CanalTcpCliente("127.0.0.1", 5000);


            cboUsuarios.DropDownStyle = ComboBoxStyle.DropDownList;
            cboUsuarios.Location = new Point(225, 20);
            cboUsuarios.Size = new Size(190, 30);
            cboUsuarios.Visible = false;
            cboUsuarios.SelectedIndexChanged += CboUsuarios_SelectedIndexChanged;
            Controls.Add(cboUsuarios);

  
            btnNotificacoes.Text = "●";
            btnNotificacoes.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            btnNotificacoes.Size = new Size(42, 34);
            btnNotificacoes.Location = new Point(820, 18);
            btnNotificacoes.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnNotificacoes.Visible = false;
            btnNotificacoes.Enabled = false;
            btnNotificacoes.BackColor = Color.LimeGreen;
            btnNotificacoes.ForeColor = Color.White;
            btnNotificacoes.FlatStyle = FlatStyle.Flat;
            btnNotificacoes.FlatAppearance.BorderSize = 0;
            btnNotificacoes.Click += BtnNotificacoes_Click;
            Controls.Add(btnNotificacoes);

        
            btnConfiguracoes.Text = "⚙";
            btnConfiguracoes.Font = new Font("Segoe UI Symbol", 13F);
            btnConfiguracoes.Size = new Size(35, 35);
            btnConfiguracoes.Location = new Point(20, 17);
            btnConfiguracoes.FlatStyle = FlatStyle.Flat;
            btnConfiguracoes.FlatAppearance.BorderSize = 0;
            btnConfiguracoes.BackColor = Color.White;
            btnConfiguracoes.ForeColor = Color.FromArgb(70, 70, 70);
            btnConfiguracoes.Cursor = Cursors.Hand;
            btnConfiguracoes.Click += BtnConfiguracoes_Click;
            Controls.Add(btnConfiguracoes);

            temporizador = new Timer { Interval = 300 };
            temporizador.Tick += Temporizador_Tick;
            tabConversas.SelectedIndexChanged += TabConversas_SelectedIndexChanged;
            FormClosing += FrmChat_FormClosing;
            Text = "Mensageiro - " + apelido;

            CarregarCor();
            CarregarContatos();
            temporizador.Start();
            // Registra imediatamente a conexão TCP deste usuário no servidor.
            try
            {
                aguardandoUsuarios = true;
                canalTcp.Enviar("USUARIOS|" + apelido);
            }
            catch (Exception erro)
            {
                aguardandoUsuarios = false;
                MessageBox.Show("Não foi possível iniciar a comunicação TCP: " + erro.Message);
            }
        }

        private string ObterPastaDados()
        {
            string pasta = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MensageiroCompartilhado");
            Directory.CreateDirectory(pasta);
            return pasta;
        }

        private string ObterCaminhoContatos()
        {
            string id = Convert.ToBase64String(Encoding.UTF8.GetBytes(apelido)).Replace("/", "_").Replace("+", "-").Replace("=", "");
            return Path.Combine(ObterPastaDados(), "contatos_" + id + ".txt");
        }

        private void SalvarContatos()
        {
            File.WriteAllLines(ObterCaminhoContatos(), conversas.Keys.ToArray());
        }

        private void CarregarContatos()
        {
            string caminho = ObterCaminhoContatos();
            if (!File.Exists(caminho)) return;
            foreach (string contato in File.ReadAllLines(caminho))
                if (!string.IsNullOrWhiteSpace(contato)) CriarConversa(contato.Trim(), false);
        }

        private void btnNovaConversa_Click(object sender, EventArgs e)
        {
            if (cboUsuarios.Visible)
            {
                cboUsuarios.Visible = false;
                return;
            }
            cboUsuarios.Items.Clear();
            cboUsuarios.Text = "Carregando usuários...";
            cboUsuarios.Visible = true;
            if (aguardandoUsuarios) return;
            try
            {
                canalTcp.Enviar("USUARIOS|" + apelido);
                aguardandoUsuarios = true;
            }
            catch (Exception erro)
            {
                cboUsuarios.Visible = false;
                MessageBox.Show("Não foi possível consultar os usuários: " + erro.Message);
            }
        }

        private void CboUsuarios_SelectedIndexChanged(object sender, EventArgs e)
        {
            ContatoItem item = cboUsuarios.SelectedItem as ContatoItem;
            if (item == null) return;
            AbrirConversa(item.Apelido);
            cboUsuarios.Visible = false;
        }

        private void AbrirConversa(string contato)
        {
            if (string.IsNullOrWhiteSpace(contato) || contato.Equals(apelido, StringComparison.OrdinalIgnoreCase)) return;
            if (conversas.ContainsKey(contato))
            {
                SelecionarConversa(contato);
                return;
            }
            CriarConversa(contato, true);
        }

        private void CriarConversa(string contato, bool salvar)
        {
            if (conversas.ContainsKey(contato))
            {
                SelecionarConversa(contato);
                return;
            }

            TabPage pagina = new TabPage(contato) { Tag = contato };
            FlowLayoutPanel painel = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                Padding = new Padding(8),
                BackColor = Color.White
            };
            painel.SizeChanged += (s, e) => AjustarLarguraBaloes(painel);
            pagina.Controls.Add(painel);
            conversas.Add(contato, painel);
            tabConversas.TabPages.Add(pagina);
            tabConversas.SelectedTab = pagina;
            if (salvar) SalvarContatos();
            SolicitarLista();
        }

        private void SelecionarConversa(string contato)
        {
            foreach (TabPage pagina in tabConversas.TabPages)
                if (string.Equals(pagina.Tag as string, contato, StringComparison.OrdinalIgnoreCase))
                {
                    tabConversas.SelectedTab = pagina;
                    return;
                }
        }

        private string ObterContatoSelecionado()
        {
            return tabConversas.SelectedTab == null ? null : tabConversas.SelectedTab.Tag as string;
        }

        private void SolicitarLista()
        {
            string contato = ObterContatoSelecionado();
            if (contato == null || encerrando) return;
            if (aguardandoLista) { atualizacaoPendente = true; return; }
            contatoAguardando = contato;
            canalTcp.Enviar("LISTAR|" + apelido + "|" + contato);
            aguardandoLista = true;
            inicioSolicitacao = DateTime.Now;
        }

        private void TabConversas_SelectedIndexChanged(object sender, EventArgs e) { SolicitarLista(); }

        private void AtualizarMensagens(string contato, string conteudo)
        {
            if (!conversas.ContainsKey(contato)) return;
            FlowLayoutPanel painel = conversas[contato];
            painel.SuspendLayout();
            painel.Controls.Clear();

            // Cada registro começa com HH:mm - autor: . Quebras de linha dentro da mensagem são preservadas.
            MatchCollection registros = Regex.Matches(conteudo ?? "", @"(?m)^\d{2}:\d{2} - .*?(?=^\d{2}:\d{2} - |\z)", RegexOptions.Singleline);
            foreach (Match registro in registros)
                AdicionarBalao(painel, registro.Value.TrimEnd('\r', '\n'));

            if (registros.Count == 0 && !string.IsNullOrWhiteSpace(conteudo))
                AdicionarBalao(painel, conteudo);

            painel.ResumeLayout();
            if (painel.Controls.Count > 0) painel.ScrollControlIntoView(painel.Controls[painel.Controls.Count - 1]);
        }

        private void AdicionarBalao(FlowLayoutPanel painel, string registro)
        {
            Match m = Regex.Match(registro, @"^(\d{2}:\d{2}) - (.*?): (.*)$", RegexOptions.Singleline);
            string hora = m.Success ? m.Groups[1].Value : "";
            string autor = m.Success ? m.Groups[2].Value : "";
            string texto = m.Success ? m.Groups[3].Value : registro;
            texto = Regex.Replace(texto, @"arquivo://(\S+)", "https://arquivo.local/$1", RegexOptions.IgnoreCase);
            bool minha = autor.Equals(apelido, StringComparison.OrdinalIgnoreCase);

            Panel linha = new Panel { Width = Math.Max(250, painel.ClientSize.Width - 35), Height = 1, Margin = new Padding(0, 3, 0, 5) };
            Panel balao = new Panel { BackColor = minha ? coresBaloes[indiceCor] : Color.FromArgb(238, 238, 238), Padding = new Padding(9), Width = Math.Min(650, Math.Max(220, painel.ClientSize.Width - 90)), AutoSize = false };
            Label lblAutor = new Label { Text = minha ? "Você" : autor, AutoSize = true, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold), ForeColor = Color.FromArgb(65, 65, 65), Location = new Point(9, 6) };
            RichTextBox corpo = new RichTextBox { BorderStyle = BorderStyle.None, ReadOnly = true, DetectUrls = true, ScrollBars = RichTextBoxScrollBars.None, BackColor = balao.BackColor, Font = new Font("Segoe UI", 10F), Location = new Point(8, 25), Width = balao.Width - 16, Text = texto };
            corpo.LinkClicked += RtbMensagens_LinkClicked;
            Size medida = TextRenderer.MeasureText(texto + " ", corpo.Font, new Size(corpo.Width - 8, 1000), TextFormatFlags.WordBreak);
            corpo.Height = Math.Max(24, medida.Height + 8);
            Label lblHora = new Label { Text = hora, AutoSize = true, Font = new Font("Segoe UI", 7.5F), ForeColor = Color.DimGray, Location = new Point(9, corpo.Bottom + 2) };
            balao.Height = lblHora.Bottom + 7;
            balao.Controls.Add(lblAutor); balao.Controls.Add(corpo); balao.Controls.Add(lblHora);
            linha.Height = balao.Height + 4;
            balao.Location = new Point(minha ? Math.Max(0, linha.Width - balao.Width) : 0, 0);
            linha.Controls.Add(balao);
            painel.Controls.Add(linha);
        }

        private void AjustarLarguraBaloes(FlowLayoutPanel painel)
        {
            foreach (Control controle in painel.Controls)
            {
                Panel linha = controle as Panel;
                if (linha == null) continue;
                linha.Width = Math.Max(250, painel.ClientSize.Width - 35);
                if (linha.Controls.Count > 0)
                {
                    Panel balao = linha.Controls[0] as Panel;
                    if (balao != null)
                    {
                        bool minha = balao.Controls.Count > 0 && balao.Controls[0].Text == "Você";
                        balao.Left = minha ? Math.Max(0, linha.Width - balao.Width) : 0;
                    }
                }
            }
        }

        private void btnEnviar_Click(object sender, EventArgs e)
        {
            string destinatario = ObterContatoSelecionado();
            string texto = txtMensagem.Text;
            if (destinatario == null) { MessageBox.Show("Selecione uma conversa."); return; }
            if (string.IsNullOrWhiteSpace(texto)) { MessageBox.Show("Digite uma mensagem."); return; }
            canalTcp.Enviar("ENVIAR|" + apelido + "|" + destinatario + "|" + DateTime.Now.ToString("o") + "|" + CodificarTexto(texto));
            txtMensagem.Clear(); txtMensagem.Focus();
        }

        private void btnAnexar_Click(object sender, EventArgs e)
        {
            string destinatario = ObterContatoSelecionado();
            if (destinatario == null) { MessageBox.Show("Selecione uma conversa."); return; }
            using (OpenFileDialog seletor = new OpenFileDialog { Title = "Selecionar arquivo", CheckFileExists = true, Multiselect = false })
            {
                if (seletor.ShowDialog() != DialogResult.OK) return;
                FileInfo info = new FileInfo(seletor.FileName);
                if (info.Length > LimiteArquivo) { MessageBox.Show("O arquivo ultrapassa o limite de 5 MB."); return; }
                try
                {
                    string dados = Convert.ToBase64String(File.ReadAllBytes(seletor.FileName));
                    string comando = "ENVIARARQUIVO|" + apelido + "|" + destinatario + "|" + DateTime.Now.ToString("o") + "|" + CodificarTexto("Arquivo enviado") + "|" + CodificarTexto(Path.GetFileName(seletor.FileName)) + "|" + dados;
                    canalTcp.Enviar(comando);
                }
                catch (Exception erro) { MessageBox.Show("Não foi possível enviar o arquivo: " + erro.Message); }
            }
        }

        private string CodificarTexto(string texto)
        {
            return texto.Replace("%", "%25").Replace("|", "%7C").Replace("\r", "%0D").Replace("\n", "%0A");
        }

        private void RtbMensagens_LinkClicked(object sender, LinkClickedEventArgs e)
        {
            const string prefixo = "https://arquivo.local/";
            if (e.LinkText.StartsWith(prefixo, StringComparison.OrdinalIgnoreCase)) AbrirAnexo(e.LinkText.Substring(prefixo.Length));
        }

        private void AbrirAnexo(string identificador)
        {
            if (string.IsNullOrWhiteSpace(identificador) || Path.GetFileName(identificador) != identificador || identificador.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0) { MessageBox.Show("Identificador de arquivo inválido."); return; }
            string caminho = Path.Combine(ObterPastaDados(), "Arquivos", identificador);
            if (!File.Exists(caminho)) { MessageBox.Show("O arquivo não foi encontrado na pasta compartilhada."); return; }
            try { Process.Start(new ProcessStartInfo { FileName = caminho, UseShellExecute = true }); }
            catch (Exception erro) { MessageBox.Show("Não foi possível abrir o arquivo: " + erro.Message); }
        }

        private void Temporizador_Tick(object sender, EventArgs e)
        {
            try
            {
                string resposta = canalTcp.Receber();
                if (resposta == null) return;

                if (resposta.StartsWith("NOVA_MENSAGEM|"))
                {
                    string remetente = resposta.Substring("NOVA_MENSAGEM|".Length).Trim();
                    if (!string.IsNullOrWhiteSpace(remetente) && !notificacoesPendentes.Contains(remetente, StringComparer.OrdinalIgnoreCase)) notificacoesPendentes.Add(remetente);
                    AtualizarBotaoNotificacao();
                    if (aguardandoLista) atualizacaoPendente = true;
                    else if (string.Equals(remetente, ObterContatoSelecionado(), StringComparison.OrdinalIgnoreCase)) SolicitarLista();
                }
                else if (resposta.StartsWith("OK|ENVIAR|") || resposta.StartsWith("OK|ENVIARARQUIVO|"))
                {
                    if (aguardandoLista) atualizacaoPendente = true; else SolicitarLista();
                }
                else if (resposta.StartsWith("OK|LISTAR|"))
                {
                    string contato = contatoAguardando;
                    string conteudo = resposta.Substring("OK|LISTAR|".Length);
                    aguardandoLista = false; contatoAguardando = null;
                    if (contato != null) AtualizarMensagens(contato, conteudo);
                    bool atualizar = atualizacaoPendente || !string.Equals(contato, ObterContatoSelecionado(), StringComparison.OrdinalIgnoreCase);
                    atualizacaoPendente = false;
                    if (atualizar) SolicitarLista();
                }
                else if (resposta.StartsWith("OK|USUARIOS|"))
                {
                    aguardandoUsuarios = false;
                    string base64 = resposta.Substring("OK|USUARIOS|".Length);
                    string lista = Encoding.UTF8.GetString(Convert.FromBase64String(base64));
                    cboUsuarios.Items.Clear();
                    foreach (string linha in lista.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string[] partes = linha.Split('|');
                        if (partes.Length == 2) cboUsuarios.Items.Add(new ContatoItem { Apelido = partes[0], Online = partes[1] == "1" });
                    }
                    if (cboUsuarios.Items.Count == 0) cboUsuarios.Text = "Nenhum usuário cadastrado";
                    else { cboUsuarios.SelectedIndex = -1; cboUsuarios.DroppedDown = true; }
                }
                else if (resposta.StartsWith("ERRO|"))
                {
                    if (aguardandoLista) { aguardandoLista = false; contatoAguardando = null; }
                    if (aguardandoUsuarios) { aguardandoUsuarios = false; cboUsuarios.Visible = false; }
                    MessageBox.Show(resposta, "Erro no mensageiro");
                    if (atualizacaoPendente) { atualizacaoPendente = false; SolicitarLista(); }
                }

                if (aguardandoLista && (DateTime.Now - inicioSolicitacao).TotalSeconds > 5)
                { aguardandoLista = false; contatoAguardando = null; SolicitarLista(); }
            }
            catch (Exception erro)
            {
                temporizador.Stop();
                MessageBox.Show("Erro na comunicação: " + erro.Message);
            }
        }

        private void AtualizarBotaoNotificacao()
        {
            bool tem = notificacoesPendentes.Count > 0;
            btnNotificacoes.Visible = tem;
            btnNotificacoes.Enabled = tem;
            btnNotificacoes.BackColor = tem ? Color.LimeGreen : SystemColors.Control;
            btnNotificacoes.ForeColor = tem ? Color.White : Color.Gray;
            btnNotificacoes.Text = tem ? "● " + notificacoesPendentes.Count : "●";
        }

        private void BtnNotificacoes_Click(object sender, EventArgs e)
        {
            if (notificacoesPendentes.Count == 0) return;
            string contato = notificacoesPendentes[0];
            notificacoesPendentes.RemoveAt(0);
            AbrirConversa(contato);
            AtualizarBotaoNotificacao();
        }

        private void BtnConfiguracoes_Click(object sender, EventArgs e)
        {
            ContextMenuStrip menu = new ContextMenuStrip();
            for (int i = 0; i < coresBaloes.Length; i++)
            {
                int indice = i;
                ToolStripMenuItem item = new ToolStripMenuItem("Cor " + (i + 1));
                item.BackColor = coresBaloes[i];
                item.Checked = indiceCor == i;
                item.Click += (s, args) => { indiceCor = indice; SalvarCor(); RecarregarConversaSelecionada(); };
                menu.Items.Add(item);
            }
            menu.Show(btnConfiguracoes, new Point(0, btnConfiguracoes.Height));
        }

        private string ObterCaminhoCor() { return Path.Combine(ObterPastaDados(), "cor_baloes_" + Convert.ToBase64String(Encoding.UTF8.GetBytes(apelido)).Replace("/", "_").Replace("+", "-").Replace("=", "") + ".txt"); }
        private void CarregarCor() { try { string p = ObterCaminhoCor(); if (File.Exists(p)) { int valor; if (int.TryParse(File.ReadAllText(p), out valor) && valor >= 0 && valor < coresBaloes.Length) indiceCor = valor; } } catch { indiceCor = 0; } }
        private void SalvarCor() { try { File.WriteAllText(ObterCaminhoCor(), indiceCor.ToString()); } catch (Exception erro) { MessageBox.Show("Não foi possível salvar a cor: " + erro.Message); } }
        private void RecarregarConversaSelecionada() { string contato = ObterContatoSelecionado(); if (contato != null) SolicitarLista(); }

        private void btnSair_Click(object sender, EventArgs e) { Close(); }
        private void FrmChat_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (encerrando) return;
            encerrando = true;
            if (temporizador != null) temporizador.Stop();
            try { if (canalTcp != null) canalTcp.Enviar("SAIR|" + apelido); } catch { }
            try { if (canalTcp != null) canalTcp.Dispose(); } catch { }
        }
    }
}
