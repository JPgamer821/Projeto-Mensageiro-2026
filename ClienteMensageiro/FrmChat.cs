using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using ComunicacaoCompartilhada;

namespace ClienteMensageiro
{
    public partial class FrmChat : Form
    {
        private const int LimiteArquivo = 5 * 1024 * 1024;
        private readonly string apelido;
        private readonly ICanalDeComunicacao canal;
        private DateTime ultimaConsulta;
        private readonly Dictionary<string, string> historicos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private Timer temporizador;
        private bool aguardandoLista;
        private bool atualizacaoPendente;
        private bool aguardandoUsuarios;
        private bool aguardandoAdicionarContato;
        private string contatoAdicionadoAguardando;
        private bool encerrando;
        private DateTime inicioSolicitacao;
        private string contatoAguardando;
        private bool abrirSeletorAdicionarContato;

        private readonly Dictionary<string, FlowLayoutPanel> conversas =
            new Dictionary<string, FlowLayoutPanel>(StringComparer.OrdinalIgnoreCase);
        private readonly List<string> notificacoesPendentes = new List<string>();
        private readonly Panel pnlContatos = new Panel();
        private readonly Label lblContatos = new Label();
        private readonly Label lblBusca = new Label();
        private readonly TextBox txtBuscaContato = new TextBox();
        private readonly ListBox listaContatos = new ListBox();
        private readonly Label lblContatoAtual = new Label();
        private readonly Button btnPerfil = new Button();
        private readonly Button btnAudio = new Button();
        private readonly Timer timerAudio = new Timer { Interval = 200 };
        private GravadorAudio gravador;
        private DateTime inicioAudio;
        private string destinatarioAudio;
        private System.Media.SoundPlayer reprodutor;
        private MemoryStream fluxoAudio;
        private bool aguardandoAudio;
        private DateTime inicioDownloadAudio;
        private readonly Dictionary<string, Image> fotos = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string> codigosFotos = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, ContatoItem> usuariosDisponiveis =
            new Dictionary<string, ContatoItem>(StringComparer.OrdinalIgnoreCase);
        private bool atualizandoContatos;
        private DateTime ultimaConsultaUsuarios;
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
        private readonly ContextMenuStrip menuPerfil = new ContextMenuStrip();

        public FrmChat(string apelido, ICanalDeComunicacao canal)
        {
            InitializeComponent();
            btnNovaConversa.Text = "Atualizar contatos";
            pnlTitulo.Controls.Add(btnNovaConversa);
            btnNovaConversa.BringToFront();
            this.apelido = apelido;
            this.canal = canal ?? throw new ArgumentNullException(nameof(canal));


            MontarBarraContatos();
            MontarBotaoAudio();
            btnPerfil.Text = "Minha foto";
            btnPerfil.Size = new Size(138, 48);
            btnPerfil.Location = new Point(245, 19);
            btnPerfil.TextImageRelation = TextImageRelation.ImageBeforeText;
            btnPerfil.FlatStyle = FlatStyle.Flat;
            btnPerfil.FlatAppearance.BorderSize = 0;
            btnPerfil.Cursor = Cursors.Hand;
            menuPerfil.Items.Add("Trocar foto de perfil", null,
                (s, e) => BeginInvoke((Action)TrocarFoto));
            menuPerfil.Items.Add("Remover foto", null,
                (s, e) => BeginInvoke((Action)(() => EnviarFoto("-"))));
            btnPerfil.Click += (s, e) =>
                menuPerfil.Show(btnPerfil, new Point(0, btnPerfil.Height));
            pnlTitulo.Controls.Add(btnPerfil);
            btnPerfil.BringToFront();

            btnNotificacoes.Text = "●";
            btnNotificacoes.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            btnNotificacoes.Size = new Size(42, 34);
            btnNotificacoes.Location = new Point(pnlTitulo.Width - 237,25);
            btnNotificacoes.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnNotificacoes.Visible = false;
            btnNotificacoes.Enabled = false;
            btnNotificacoes.BackColor = Color.LimeGreen;
            btnNotificacoes.ForeColor = Color.White;
            btnNotificacoes.FlatStyle = FlatStyle.Flat;
            btnNotificacoes.FlatAppearance.BorderSize = 0;
            btnNotificacoes.FlatStyle = FlatStyle.Flat;
            btnNotificacoes.FlatAppearance.BorderSize = 2;
            btnNotificacoes.FlatAppearance.BorderColor = Color.Black;
            btnNotificacoes.FlatStyle = FlatStyle.Flat;
            btnNotificacoes.FlatAppearance.BorderSize = 2;
            btnNotificacoes.FlatAppearance.BorderColor = Color.DarkGreen;

            btnNotificacoes.TextAlign = ContentAlignment.MiddleCenter;
            btnNotificacoes.AutoSize = false;
            btnNotificacoes.Size = new Size(80, 35);
            btnNotificacoes.Click += BtnNotificacoes_Click;
            pnlTitulo.Controls.Add(btnNotificacoes);
            btnNotificacoes.BringToFront();


            btnConfiguracoes.Text = "⚙";
            btnConfiguracoes.Font = new Font("Segoe UI Symbol", 16F);
            btnConfiguracoes.Size = new Size(38, 36);
            btnConfiguracoes.Location = new Point(12, 11);
            btnConfiguracoes.FlatStyle = FlatStyle.Flat;
            btnConfiguracoes.FlatAppearance.BorderSize = 0;
            btnConfiguracoes.BackColor = pnlTitulo.BackColor;
            btnConfiguracoes.ForeColor = Color.FromArgb(45, 45, 45);
            btnConfiguracoes.Cursor = Cursors.Hand;
            btnConfiguracoes.Click += BtnConfiguracoes_Click;

            pnlTitulo.Controls.Add(btnConfiguracoes);
            btnConfiguracoes.BringToFront();
            temporizador = new Timer { Interval = 300 };
            temporizador.Tick += Temporizador_Tick;
            tabConversas.SelectedIndexChanged += TabConversas_SelectedIndexChanged;
            FormClosing += FrmChat_FormClosing;
            Text = "Mensageiro - " + apelido;

            lblTitulo.Text = "Mensageiro - " + apelido;

            pnlTitulo.MouseDown += BarraTitulo_MouseDown;
            lblTitulo.MouseDown += BarraTitulo_MouseDown;

            btnMinimizar.Click += BtnMinimizar_Click;
            btnMaximizar.Click += BtnMaximizar_Click;
            btnFechar.Click += BtnFechar_Click;

            CarregarCor();
            AplicarTema();
            try { CarregarContatos(); }
            catch (IOException erro) { MessageBox.Show("Erro ao carregar contatos: " + erro.Message); }
            catch (UnauthorizedAccessException erro) { MessageBox.Show("Erro ao carregar contatos: " + erro.Message); }
            temporizador.Start();

            try
            {
                aguardandoUsuarios = true;
                ultimaConsultaUsuarios = DateTime.Now;
                canal.Enviar("USUARIOS|" + apelido);
                canal.Enviar("NAOLIDAS|" + apelido);
                canal.Enviar("PERFIL|" + apelido);
            }
            catch (Exception erro)
            {
                aguardandoUsuarios = false;
                MessageBox.Show("Não foi possível iniciar a comunicação: " + erro.Message);
            }


        }


        private sealed class ContatoItem
        {
            public string Apelido { get; set; }
            public bool Online { get; set; }
            public override string ToString()
            {
                return (Online ? "●  " : "○  ") + Apelido + (Online ? "  (online)" : "  (offline)");
            }
        }


        [DllImport("user32.dll")]
        private static extern bool ReleaseCapture();

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(
            IntPtr hWnd, int Msg, int wParam, int lParam);


        private void BarraTitulo_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                ReleaseCapture();
                SendMessage(this.Handle, 0xA1, 0x2, 0);
            }
        }


        private void BtnMinimizar_Click(object sender, EventArgs e)
        {
            WindowState = FormWindowState.Minimized;
        }


        private void BtnMaximizar_Click(object sender, EventArgs e)
        {
            if (WindowState == FormWindowState.Maximized)
            {
                WindowState = FormWindowState.Normal;
                btnMaximizar.Text = "□";
            }
            else
            {
                MaximizedBounds = Screen.FromControl(this).WorkingArea;
                WindowState = FormWindowState.Maximized;
                btnMaximizar.Text = "❐";
            }
        }

        private void BtnFechar_Click(object sender, EventArgs e)
        {
            Close();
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
            try { File.WriteAllLines(ObterCaminhoContatos(), conversas.Keys.ToArray()); }
            catch (IOException erro) { MessageBox.Show("Erro ao salvar contatos: " + erro.Message); }
            catch (UnauthorizedAccessException erro) { MessageBox.Show("Erro ao salvar contatos: " + erro.Message); }
        }

        private void CarregarContatos()
        {
            string caminho = ObterCaminhoContatos();
            if (!File.Exists(caminho)) return;
            foreach (string contato in File.ReadAllLines(caminho))
                if (!string.IsNullOrWhiteSpace(contato)) CriarConversa(contato.Trim(), false);
        }

        private void MontarBarraContatos()
        {
            pnlContatos.Location = new Point(16, 98);
            pnlContatos.Size = new Size(270, 586);
            pnlContatos.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            pnlContatos.BackColor = Color.White;

            lblContatos.Text = "Conversas";
            lblContatos.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblContatos.ForeColor = Color.FromArgb(45, 45, 45);
            lblContatos.Location = new Point(12, 12);
            lblContatos.Size = new Size(246, 32);

            lblBusca.Text = "Buscar contato";
            lblBusca.Font = new Font("Segoe UI", 9F);
            lblBusca.ForeColor = Color.DimGray;
            lblBusca.Location = new Point(12, 48);
            lblBusca.Size = new Size(246, 20);

            txtBuscaContato.Location = new Point(12, 70);
            txtBuscaContato.Size = new Size(246, 26);
            txtBuscaContato.Font = new Font("Segoe UI", 10F);
            txtBuscaContato.TextChanged += (s, e) => AtualizarBarraContatos();

            listaContatos.Location = new Point(0, 110);
            listaContatos.Size = new Size(270, 476);
            listaContatos.Anchor = AnchorStyles.Top | AnchorStyles.Bottom |
                AnchorStyles.Left | AnchorStyles.Right;
            listaContatos.BorderStyle = BorderStyle.None;
            listaContatos.DrawMode = DrawMode.OwnerDrawFixed;
            listaContatos.ItemHeight = 68;
            listaContatos.IntegralHeight = false;
            listaContatos.BackColor = Color.White;
            listaContatos.DrawItem += DesenharContato;
            listaContatos.SelectedIndexChanged += (s, e) =>
            {
                if (atualizandoContatos) return;
                ContatoItem item = listaContatos.SelectedItem as ContatoItem;
                if (item != null)
                {
                    AbrirConversa(item.Apelido);
                    AtualizarBarraContatos();
                }
            };

            pnlContatos.Controls.Add(lblContatos);
            pnlContatos.Controls.Add(lblBusca);
            pnlContatos.Controls.Add(txtBuscaContato);
            pnlContatos.Controls.Add(listaContatos);
            Controls.Add(pnlContatos);

            lblContatoAtual.Location = new Point(298, 98);
            lblContatoAtual.Size = new Size(786, 32);
            lblContatoAtual.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblContatoAtual.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblContatoAtual.Padding = new Padding(10, 0, 0, 0);
            lblContatoAtual.TextAlign = ContentAlignment.MiddleLeft;
            lblContatoAtual.Text = "Selecione um contato";
            Controls.Add(lblContatoAtual);
        }

        private void AtualizarBarraContatos()
        {
            string selecionado = ObterContatoSelecionado();
            string filtro = txtBuscaContato.Text.Trim();

            var nomes = usuariosDisponiveis.Keys.Concat(conversas.Keys)
                .Concat(notificacoesPendentes)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Where(n => !string.Equals(n, apelido, StringComparison.OrdinalIgnoreCase))
                .Where(n => n.IndexOf(filtro, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderByDescending(n => notificacoesPendentes.Contains(n, StringComparer.OrdinalIgnoreCase))
                .ThenBy(n => n, StringComparer.OrdinalIgnoreCase)
                .ToList();

            atualizandoContatos = true;
            int topo = listaContatos.TopIndex;
            listaContatos.BeginUpdate();
            try
            {
                listaContatos.Items.Clear();
                foreach (string nome in nomes)
                {
                    ContatoItem item;
                    if (!usuariosDisponiveis.TryGetValue(nome, out item))
                        item = new ContatoItem { Apelido = nome };

                    int indice = listaContatos.Items.Add(item);
                    if (string.Equals(nome, selecionado, StringComparison.OrdinalIgnoreCase))
                        listaContatos.SelectedIndex = indice;
                }
                if (listaContatos.Items.Count > 0)
                    listaContatos.TopIndex = Math.Max(0, Math.Min(topo, listaContatos.Items.Count - 1));
            }
            finally
            {
                listaContatos.EndUpdate();
                atualizandoContatos = false;
            }

            ContatoItem atual;
            lblContatoAtual.Text = selecionado == null ? "Selecione um contato" :
                selecionado + (usuariosDisponiveis.TryGetValue(selecionado, out atual)
                    ? (atual.Online ? "  •  Online" : "  •  Offline") : "");
        }

        private void DesenharContato(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= listaContatos.Items.Count) return;
            ContatoItem item = (ContatoItem)listaContatos.Items[e.Index];
            Rectangle area = e.Bounds;
            bool selecionado = string.Equals(item.Apelido, ObterContatoSelecionado(),
                StringComparison.OrdinalIgnoreCase);
            bool naoLida = notificacoesPendentes.Contains(item.Apelido,
                StringComparer.OrdinalIgnoreCase);

            using (var fundo = new SolidBrush(selecionado ? coresBaloes[indiceCor] : Color.White))
                e.Graphics.FillRectangle(fundo, area);

            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            Rectangle avatar = new Rectangle(area.Left + 12, area.Top + 12, 44, 44);
            using (var pincel = new SolidBrush(selecionado ? Color.White : coresBaloes[indiceCor]))
                e.Graphics.FillEllipse(pincel, avatar);

            Image foto;
            if (fotos.TryGetValue(item.Apelido, out foto))
                DesenharFotoCircular(e.Graphics, foto, avatar);
            else
                using (var fonte = new Font("Segoe UI", 14F, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, item.Apelido.Substring(0, 1).ToUpperInvariant(),
                        fonte, avatar, Color.FromArgb(45, 45, 45),
                        TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

            Rectangle status = new Rectangle(avatar.Right - 10, avatar.Bottom - 10, 11, 11);
            using (var pincel = new SolidBrush(item.Online ? Color.SeaGreen : Color.Silver))
                e.Graphics.FillEllipse(pincel, status);

            using (var fonte = new Font("Segoe UI", 10F, FontStyle.Bold))
                TextRenderer.DrawText(e.Graphics, item.Apelido, fonte,
                    new Rectangle(area.Left + 68, area.Top + 11, area.Width - 100, 24),
                    Color.FromArgb(35, 35, 35), TextFormatFlags.EndEllipsis |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            using (var fonte = new Font("Segoe UI", 9F))
                TextRenderer.DrawText(e.Graphics, naoLida ? "Nova mensagem" :
                    (item.Online ? "Online" : "Offline"), fonte,
                    new Rectangle(area.Left + 68, area.Top + 36, area.Width - 100, 20),
                    naoLida ? Color.SeaGreen : Color.DimGray, TextFormatFlags.EndEllipsis |
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine);

            if (naoLida)
            {
                using (var pincel = new SolidBrush(Color.SeaGreen))
                    e.Graphics.FillEllipse(pincel, area.Right - 25, area.Top + 27, 12, 12);
            }

            using (var linha = new Pen(Color.FromArgb(235, 235, 235)))
                e.Graphics.DrawLine(linha, area.Left + 68, area.Bottom - 1,
                    area.Right - 10, area.Bottom - 1);
        }

        private static void DesenharFotoCircular(Graphics g, Image foto, Rectangle area)
        {
            var estado = g.Save();
            using (var caminho = new System.Drawing.Drawing2D.GraphicsPath())
            {
                caminho.AddEllipse(area);
                g.SetClip(caminho);
                g.DrawImage(foto, area);
            }
            g.Restore(estado);
        }

        private void AtualizarFoto(string nome, string codigo)
        {
            string anterior;
            if (codigosFotos.TryGetValue(nome, out anterior) && anterior == codigo) return;

            Image antiga;
            if (fotos.TryGetValue(nome, out antiga))
            {
                fotos.Remove(nome);
                antiga.Dispose();
            }

            if (!string.IsNullOrEmpty(codigo) && codigo != "-")
            {
                try
                {
                    using (var fluxo = new MemoryStream(Convert.FromBase64String(codigo)))
                    using (var imagem = Image.FromStream(fluxo, true, true))
                        fotos[nome] = new Bitmap(imagem);
                }
                catch (ArgumentException) { }
                catch (FormatException) { }
            }
            codigosFotos[nome] = codigo;

            if (string.Equals(nome, apelido, StringComparison.OrdinalIgnoreCase))
            {
                Image iconeAnterior = btnPerfil.Image;
                var icone = new Bitmap(32, 32);
                using (Graphics g = Graphics.FromImage(icone))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    Image propria;
                    Rectangle area = new Rectangle(0, 0, 32, 32);
                    if (fotos.TryGetValue(apelido, out propria))
                        DesenharFotoCircular(g, propria, area);
                    else
                    {
                        using (var fundo = new SolidBrush(Color.White)) g.FillEllipse(fundo, area);
                        using (var fonte = new Font("Segoe UI", 12F, FontStyle.Bold))
                            TextRenderer.DrawText(g, apelido.Substring(0, 1).ToUpperInvariant(),
                                fonte, area, Color.DimGray,
                                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
                    }
                }
                btnPerfil.Image = icone;
                if (iconeAnterior != null) iconeAnterior.Dispose();
            }
            listaContatos.Invalidate();
        }

        

        private void TrocarFoto()
        {
            using (var seletor = new OpenFileDialog())
            {
                seletor.Title = "Escolher foto de perfil";
                seletor.Filter = "Imagens|*.png;*.jpg;*.jpeg;*.bmp";
                if (seletor.ShowDialog(this) != DialogResult.OK) return;

                try
                {
                    if (new FileInfo(seletor.FileName).Length > 10 * 1024 * 1024)
                    {
                        MessageBox.Show("Escolha uma imagem de até 10 MB.");
                        return;
                    }

                    using (var original = Image.FromFile(seletor.FileName))
                    using (var miniatura = new Bitmap(96, 96))
                    using (var g = Graphics.FromImage(miniatura))
                    using (var fluxo = new MemoryStream())
                    {
                        int lado = Math.Min(original.Width, original.Height);
                        var recorte = new Rectangle((original.Width - lado) / 2,
                            (original.Height - lado) / 2, lado, lado);
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawImage(original, new Rectangle(0, 0, 96, 96), recorte, GraphicsUnit.Pixel);
                        miniatura.Save(fluxo, System.Drawing.Imaging.ImageFormat.Png);
                        EnviarFoto(Convert.ToBase64String(fluxo.ToArray()));
                    }
                }
                catch (Exception erro)
                {
                    MessageBox.Show("Não foi possível abrir a imagem: " + erro.Message);
                }
            }
        }

        private void EnviarFoto(string codigo)
        {
            try { canal.Enviar("PERFIL|" + apelido + "|" + codigo); }
            catch (Exception erro) { MessageBox.Show("Erro ao salvar foto: " + erro.Message); }
        }

        private void btnNovaConversa_Click(object sender, EventArgs e)
        {
            ConsultarUsuarios();
            txtBuscaContato.Focus();
        }

        private void ConsultarUsuarios()
        {
            if (aguardandoUsuarios) return;
            try
            {
                canal.Enviar("USUARIOS|" + apelido);
                aguardandoUsuarios = true;
                ultimaConsultaUsuarios = DateTime.Now;
            }
            catch (Exception erro)
            {
                MessageBox.Show("Não foi possível consultar os usuários: " + erro.Message);
            }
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


        private void AplicarTema()
        {
            Color cor = coresBaloes[indiceCor];

            Color corTopo = ControlPaint.Dark(cor, 0.08f);
            Color corFundo = ControlPaint.Light(cor, 0.72f);

            // Cor geral da janela.
            this.BackColor = cor;

            // Barra superior.
            pnlTitulo.BackColor = corTopo;
            lblTitulo.BackColor = corTopo;
            lblTitulo.ForeColor = Color.FromArgb(45, 45, 45);

            // Botões da barra superior.
            btnMinimizar.BackColor = corTopo;
            btnMaximizar.BackColor = corTopo;
            btnFechar.BackColor = corTopo;

            btnConfiguracoes.BackColor = corTopo;
            btnConfiguracoes.ForeColor = Color.FromArgb(45, 45, 45);

            // Outros controles.
            btnNovaConversa.BackColor = corFundo;
            lblContatoAtual.BackColor = corFundo;
            btnPerfil.BackColor = corFundo;
            listaContatos.Invalidate();
            txtMensagem.BackColor = corFundo;
            btnEnviar.BackColor = cor;
            btnAnexar.BackColor = corFundo;
            if (gravador == null) btnAudio.BackColor = corFundo;

            // Fundo das conversas existentes.
            foreach (var painel in conversas.Values)
            {
                painel.BackColor = corFundo;

                foreach (Control controle in painel.Controls)
                {
                    controle.BackColor = corFundo;
                }
            }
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
                BackColor = ControlPaint.Light(coresBaloes[indiceCor], 0.72f)
            };
            painel.SizeChanged += (s, e) => AjustarLarguraBaloes(painel);
            pagina.Controls.Add(painel);
            conversas.Add(contato, painel);
            tabConversas.TabPages.Add(pagina);
            tabConversas.SelectedTab = pagina;
            if (salvar) SalvarContatos();
            AtualizarBarraContatos();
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
            try
            {
                canal.Enviar("LISTAR|" + apelido + "|" + contato);
                aguardandoLista = true;
                inicioSolicitacao = DateTime.Now;
            }
            catch (Exception erro)
            {
                contatoAguardando = null;
                MessageBox.Show("Não foi possível consultar a conversa: " + erro.Message);
            }
        }

        private void TabConversas_SelectedIndexChanged(object sender, EventArgs e)
        {
            string contato = ObterContatoSelecionado();

            if (contato != null)
                MarcarContatoLido(contato);

            AtualizarBarraContatos();
            SolicitarLista();
        }


        private void AtualizarMensagens(string contato, string conteudo)
        {
            if (!conversas.ContainsKey(contato))
                return;

            FlowLayoutPanel painel = conversas[contato];

            painel.SuspendLayout();
            painel.Controls.Clear();

            MatchCollection registros = Regex.Matches(
                conteudo ?? "",
                @"(?m)^\d{2}:\d{2} - .*?(?=^\d{2}:\d{2} - |\z)",
                RegexOptions.Singleline);

            foreach (Match registro in registros)
            {
                AdicionarBalao(
                    painel,
                    registro.Value.TrimEnd('\r', '\n'),
                    contato);
            }

            if (registros.Count == 0 &&
                !string.IsNullOrWhiteSpace(conteudo))
            {
                AdicionarBalao(painel, conteudo, contato);
            }

            painel.ResumeLayout();

            if (painel.Controls.Count > 0)
            {
                painel.ScrollControlIntoView(
                    painel.Controls[painel.Controls.Count - 1]);
            }
        }



        private void AdicionarBalao(
            FlowLayoutPanel painel,
            string registro,
            string contato)
        {
            Match m = Regex.Match(
                registro,
                @"^(\d{2}:\d{2}) - (.*?): (.*)$",
                RegexOptions.Singleline);

            string hora = m.Success ? m.Groups[1].Value : "";
            string autor = m.Success ? m.Groups[2].Value : "";
            string texto = m.Success ? m.Groups[3].Value : registro;

            Match identificador = Regex.Match(
                texto,
                @"\[MSGID:([a-fA-F0-9]+)\]");

            string idMensagem = identificador.Success
                ? identificador.Groups[1].Value
                : null;

            texto = Regex.Replace(
                texto,
                @"\s*\[MSGID:[a-fA-F0-9]+\]\s*",
                " ").Trim();

            Match audio = Regex.Match(texto, @"\[AUDIO:(\d{1,2})\]");
            bool ehAudio = audio.Success && !string.IsNullOrEmpty(idMensagem);
            if (ehAudio) texto = "Mensagem de voz • " + audio.Groups[1].Value + "s";

            texto = Regex.Replace(
                texto,
                @"arquivo://(\S+)",
                "https://arquivo.local/$1",
                RegexOptions.IgnoreCase);

            bool minha = autor.Equals(
                apelido,
                StringComparison.OrdinalIgnoreCase);

            Panel linha = new Panel
            {
                Width = Math.Max(250, painel.ClientSize.Width - 35),
                Height = 1,
                Margin = new Padding(0, 3, 0, 5)
            };

            Panel balao = new Panel
            {
                BackColor = minha
                    ? coresBaloes[indiceCor]
                    : Color.FromArgb(238, 238, 238),

                Padding = new Padding(9),
                Width = Math.Min(
                    650,
                    Math.Max(220, (int)(painel.ClientSize.Width * 0.72))),
                AutoSize = false
            };

            Label lblAutor = new Label
            {
                Text = minha ? "Você" : autor,
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(65, 65, 65),
                Location = new Point(9, 6)
            };

            RichTextBox corpo = new RichTextBox
            {
                BorderStyle = BorderStyle.None,
                ReadOnly = true,
                DetectUrls = true,
                ScrollBars = RichTextBoxScrollBars.None,
                BackColor = balao.BackColor,
                Font = new Font("Segoe UI", 10F),
                Location = new Point(8, 25),
                Width = balao.Width - 16,
                Text = texto
            };

            corpo.LinkClicked += RtbMensagens_LinkClicked;

            Size medida = TextRenderer.MeasureText(
                texto + " ",
                corpo.Font,
                new Size(corpo.Width - 8, 1000),
                TextFormatFlags.WordBreak);

            corpo.Height = Math.Max(24, medida.Height + 8);

            Label lblHora = new Label
            {
                Text = hora,
                AutoSize = true,
                Font = new Font("Segoe UI", 7.5F),
                ForeColor = Color.DimGray,
                Location = new Point(9, corpo.Bottom + 2)
            };

            balao.Height = lblHora.Bottom + 7;

            balao.Controls.Add(lblAutor);
            if (ehAudio)
            {
                corpo.Visible = false;
                balao.Controls.Add(corpo);
                Button play = new Button
                {
                    Text = "▶ Reproduzir  " + audio.Groups[1].Value + "s",
                    Location = new Point(8, 25),
                    Size = new Size(145, 28),
                    FlatStyle = FlatStyle.Flat
                };
                play.Click += (s, e) => SolicitarAudio(idMensagem);
                Button parar = new Button
                {
                    Text = "■ Parar",
                    Location = new Point(160, 25),
                    Size = new Size(76, 28),
                    FlatStyle = FlatStyle.Flat
                };
                parar.Click += (s, e) => PararReproducao();
                balao.Controls.Add(play);
                balao.Controls.Add(parar);
                lblHora.Top = 57;
                balao.Height = lblHora.Bottom + 7;
            }
            else balao.Controls.Add(corpo);
            balao.Controls.Add(lblHora);

            linha.Height = balao.Height + 4;

            balao.Location = new Point(
                minha ? Math.Max(0, linha.Width - balao.Width) : 0,
                0);

            linha.Controls.Add(balao);

            if (!string.IsNullOrWhiteSpace(idMensagem))
            {
                Panel acoes = new Panel
                {
                    Name = "pnlAcoesMensagem",
                    Size = new Size(36, 68),
                    Visible = false,
                    BackColor = Color.Transparent
                };

                Button btnExcluir = new Button
                {
                    Text = "🗑",
                    Size = new Size(32, 30),
                    Location = new Point(2, 0),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    BackColor = Color.Transparent,
                    ForeColor = Color.DarkRed,
                    Font = new Font("Segoe UI Symbol", 11F),
                    Tag = idMensagem
                };

                btnExcluir.FlatAppearance.BorderSize = 0;
                btnExcluir.Click += (s, e) =>
                    ExcluirMensagem(idMensagem, contato);

                Button btnEncaminhar = new Button
                {
                    Text = "↶",
                    Size = new Size(32, 30),
                    Location = new Point(2, 34),
                    FlatStyle = FlatStyle.Flat,
                    Cursor = Cursors.Hand,
                    BackColor = Color.Transparent,
                    ForeColor = Color.DarkSlateBlue,
                    Font = new Font("Segoe UI Symbol", 13F),
                    Tag = idMensagem
                };

                btnEncaminhar.FlatAppearance.BorderSize = 0;
                btnEncaminhar.Click += (s, e) =>
                    EncaminharMensagem(idMensagem);

                acoes.Controls.Add(btnExcluir);
                acoes.Controls.Add(btnEncaminhar);

                linha.Controls.Add(acoes);

                PosicionarAcoes(linha);

                DefinirHoverAcoes(linha, linha, acoes);
                DefinirHoverAcoes(balao, linha, acoes);
                DefinirHoverAcoes(lblAutor, linha, acoes);
                DefinirHoverAcoes(corpo, linha, acoes);
                DefinirHoverAcoes(lblHora, linha, acoes);
                DefinirHoverAcoes(acoes, linha, acoes);
                DefinirHoverAcoes(btnExcluir, linha, acoes);
                DefinirHoverAcoes(btnEncaminhar, linha, acoes);
            }

            painel.Controls.Add(linha);
        }



        private void PosicionarAcoes(Panel linha)
        {
            Panel balao = linha.Controls
                .OfType<Panel>()
                .FirstOrDefault(p => p.Name != "pnlAcoesMensagem");

            Panel acoes = linha.Controls
                .OfType<Panel>()
                .FirstOrDefault(p => p.Name == "pnlAcoesMensagem");

            if (balao == null || acoes == null)
                return;

            bool minha = balao.Controls.Count > 0 &&
                         balao.Controls[0].Text == "Você";

            acoes.Left = minha
                ? Math.Max(0, balao.Left - acoes.Width - 4)
                : Math.Min(linha.Width - acoes.Width, balao.Right + 4);

            acoes.Top = Math.Max(
                0,
                (balao.Height - acoes.Height) / 2);
        }

        private void DefinirHoverAcoes(
            Control controle,
            Panel linha,
            Panel acoes)
        {
            controle.MouseEnter += (s, e) =>
            {
                acoes.Visible = true;
                acoes.BringToFront();
            };

            controle.MouseLeave += (s, e) =>
            {
                Rectangle area = linha.RectangleToScreen(
                    linha.ClientRectangle);

                if (!area.Contains(Cursor.Position))
                    acoes.Visible = false;
            };
        }


        private void ExcluirMensagem(string id, string contato)
        {
            DialogResult resultado = MessageBox.Show(
                "Deseja realmente excluir esta mensagem para os dois participantes?",
                "Excluir mensagem",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (resultado != DialogResult.Yes)
                return;

            try
            {
                canal.Enviar(
                    "EXCLUIR|" + apelido + "|" + id);
            }
            catch (Exception erro)
            {
                MessageBox.Show(
                    "Não foi possível solicitar a exclusão: " + erro.Message);
            }
        }


        private void EncaminharMensagem(string id)
        {
            List<ContatoItem> contatos = conversas.Keys
                .Select(c => new ContatoItem
                {
                    Apelido = c,
                    Online = false
                })
                .ToList();

            if (contatos.Count == 0)
            {
                MessageBox.Show("Você ainda não possui contatos.");
                return;
            }

            ContatoItem selecionado;

            using (Form janela = new Form())
            using (ListBox lista = new ListBox())
            using (Label rotulo = new Label())
            using (Button confirmar = new Button())
            using (Button cancelar = new Button())
            {
                janela.Text = "Encaminhar mensagem";
                janela.FormBorderStyle = FormBorderStyle.FixedDialog;
                janela.StartPosition = FormStartPosition.CenterParent;
                janela.ClientSize = new Size(350, 330);
                janela.MinimizeBox = false;
                janela.MaximizeBox = false;
                janela.ShowInTaskbar = false;

                rotulo.Text = "Escolha o contato:";
                rotulo.Location = new Point(12, 12);
                rotulo.AutoSize = true;

                lista.Location = new Point(12, 40);
                lista.Size = new Size(326, 225);

                foreach (ContatoItem contato in contatos)
                    lista.Items.Add(contato);

                confirmar.Text = "Encaminhar";
                confirmar.Location = new Point(135, 280);
                confirmar.Size = new Size(100, 30);
                confirmar.DialogResult = DialogResult.OK;

                cancelar.Text = "Cancelar";
                cancelar.Location = new Point(245, 280);
                cancelar.Size = new Size(90, 30);
                cancelar.DialogResult = DialogResult.Cancel;

                janela.Controls.Add(rotulo);
                janela.Controls.Add(lista);
                janela.Controls.Add(confirmar);
                janela.Controls.Add(cancelar);

                janela.AcceptButton = confirmar;
                janela.CancelButton = cancelar;

                if (janela.ShowDialog(this) != DialogResult.OK)
                    return;

                selecionado = lista.SelectedItem as ContatoItem;
            }

            if (selecionado == null)
            {
                MessageBox.Show("Selecione um contato.");
                return;
            }

            try
            {
                canal.Enviar(
                    "ENCAMINHAR|" +
                    apelido + "|" +
                    selecionado.Apelido + "|" +
                    id);
            }
            catch (Exception erro)
            {
                MessageBox.Show(
                    "Não foi possível encaminhar: " + erro.Message);
            }
        }



        private void AjustarLarguraBaloes(FlowLayoutPanel painel)
        {
            foreach (Control controle in painel.Controls)
            {
                Panel linha = controle as Panel;

                if (linha == null)
                    continue;

                linha.Width = Math.Max(
                    250,
                    painel.ClientSize.Width - 35);

                Panel balao = linha.Controls
                    .OfType<Panel>()
                    .FirstOrDefault(p => p.Name != "pnlAcoesMensagem");

                if (balao != null)
                {
                    bool minha = balao.Controls.Count > 0 &&
                                 balao.Controls[0].Text == "Você";

                    balao.Width = Math.Min(650, Math.Max(220,
                        (int)(painel.ClientSize.Width * 0.72)));
                    RichTextBox corpo = balao.Controls.OfType<RichTextBox>().FirstOrDefault();
                    Label hora = balao.Controls.OfType<Label>().LastOrDefault();
                    if (corpo != null && corpo.Visible && hora != null)
                    {
                        corpo.Width = balao.Width - 16;
                        Size medida = TextRenderer.MeasureText(corpo.Text + " ",
                            corpo.Font, new Size(corpo.Width - 8, 1000),
                            TextFormatFlags.WordBreak);
                        corpo.Height = Math.Max(24, medida.Height + 8);
                        hora.Top = corpo.Bottom + 2;
                        balao.Height = hora.Bottom + 7;
                        linha.Height = balao.Height + 4;
                    }
                    balao.Left = minha
                        ? Math.Max(0, linha.Width - balao.Width)
                        : 0;

                    PosicionarAcoes(linha);
                }
            }
        }


        private void btnEnviar_Click(object sender, EventArgs e)
        {
            string destinatario = ObterContatoSelecionado();
            string texto = txtMensagem.Text;
            if (destinatario == null) { MessageBox.Show("Selecione uma conversa."); return; }
            if (string.IsNullOrWhiteSpace(texto)) { MessageBox.Show("Digite uma mensagem."); return; }
            try
            {
                canal.Enviar("ENVIAR|" + apelido + "|" + destinatario + "|" + DateTime.Now.ToString("o") + "|" + CodificarTexto(texto));
                txtMensagem.Clear();
                txtMensagem.Focus();
            }
            catch (Exception erro)
            {
                MessageBox.Show("Não foi possível enviar: " + erro.Message);
            }
        }

        private void MontarBotaoAudio()
        {
            btnAudio.Text = "🎙 ÁUDIO";
            btnAudio.Font = new Font("Segoe UI", 9F);
            btnAudio.Size = new Size(114, 38);
            btnAudio.Location = new Point(724, 650);
            btnAudio.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnAudio.Click += (s, e) =>
            {
                if (gravador == null) IniciarAudio();
                else FinalizarAudio(true);
            };
            btnAudio.MouseUp += (s, e) =>
            {
                if (e.Button == MouseButtons.Right && gravador != null)
                    FinalizarAudio(false);
            };
            Controls.Add(btnAudio);
            timerAudio.Tick += (s, e) =>
            {
                int segundos = (int)(DateTime.Now - inicioAudio).TotalSeconds;
                if (segundos >= 29) FinalizarAudio(true);
                else btnAudio.Text = "■ " + segundos.ToString("00") + "s";
            };
        }

        private void IniciarAudio()
        {
            destinatarioAudio = ObterContatoSelecionado();
            if (destinatarioAudio == null)
            {
                MessageBox.Show("Selecione uma conversa.");
                return;
            }

            try
            {
                PararReproducao();
                gravador = new GravadorAudio();
                gravador.Iniciar();
                inicioAudio = DateTime.Now;
                btnAudio.Text = "■ 00s";
                btnAudio.BackColor = Color.MistyRose;
                timerAudio.Start();
            }
            catch (Exception erro)
            {
                FinalizarAudio(false);
                MessageBox.Show("Não foi possível gravar. Confira o microfone e as permissões do Windows. " + erro.Message);
            }
        }

        private void FinalizarAudio(bool enviar)
        {
            timerAudio.Stop();
            try
            {
                if (gravador != null && enviar)
                {
                    byte[] dados = gravador.Finalizar();
                    EnviarAudio(destinatarioAudio, dados);
                }
            }
            catch (Exception erro)
            {
                MessageBox.Show("Não foi possível enviar o áudio: " + erro.Message);
            }
            finally
            {
                if (gravador != null) gravador.Dispose();
                gravador = null;
                destinatarioAudio = null;
                btnAudio.Text = "🎙 ÁUDIO";
                btnAudio.BackColor = ControlPaint.Light(coresBaloes[indiceCor], 0.72f);
            }
        }

        private void EnviarAudio(string destino, byte[] dados)
        {
            int duracao;
            if (!FormatoAudio.TentarDuracao(dados, out duracao))
                throw new InvalidOperationException("Gravação inválida ou acima de 30 segundos.");
            canal.Enviar("ENVIARAUDIO|" + apelido + "|" + destino + "|" +
                DateTime.Now.ToString("o") + "|" + Convert.ToBase64String(dados));
        }

        private void SolicitarAudio(string id)
        {
            if (aguardandoAudio) return;
            try
            {
                PararReproducao();
                canal.Enviar("BAIXARAUDIO|" + apelido + "|" + id);
                aguardandoAudio = true;
                inicioDownloadAudio = DateTime.Now;
            }
            catch (Exception erro)
            {
                MessageBox.Show("Não foi possível obter o áudio: " + erro.Message);
            }
        }

        private void ReproduzirAudio(string codigo)
        {
            aguardandoAudio = false;
            try
            {
                byte[] dados = Convert.FromBase64String(codigo);
                int duracao;
                if (!FormatoAudio.TentarDuracao(dados, out duracao))
                    throw new InvalidOperationException("Áudio inválido.");
                PararReproducao();
                fluxoAudio = new MemoryStream(dados);
                reprodutor = new System.Media.SoundPlayer(fluxoAudio);
                reprodutor.Load();
                reprodutor.Play();
            }
            catch (Exception erro)
            {
                PararReproducao();
                MessageBox.Show("Não foi possível reproduzir: " + erro.Message);
            }
        }

        private void PararReproducao()
        {
            if (reprodutor != null)
            {
                reprodutor.Stop();
                reprodutor.Dispose();
                reprodutor = null;
            }
            if (fluxoAudio != null)
            {
                fluxoAudio.Dispose();
                fluxoAudio = null;
            }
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
                    canal.Enviar(comando);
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
            string caminho = Path.Combine(ConfiguracaoCanal.PastaCompartilhada, "Arquivos", identificador);
            if (!File.Exists(caminho)) { MessageBox.Show("O arquivo não foi encontrado na pasta compartilhada."); return; }
            try { Process.Start(new ProcessStartInfo { FileName = caminho, UseShellExecute = true }); }
            catch (Exception erro) { MessageBox.Show("Não foi possível abrir o arquivo: " + erro.Message); }
        }

        private void Temporizador_Tick(object sender, EventArgs e)
        {
            try
            {
                if (aguardandoAudio && (DateTime.Now - inicioDownloadAudio).TotalSeconds > 15)
                    aguardandoAudio = false;
                if (aguardandoLista && (DateTime.Now - inicioSolicitacao).TotalSeconds > 5)
                {
                    aguardandoLista = false;
                    contatoAguardando = null;
                }

                if ((DateTime.Now - ultimaConsulta).TotalSeconds >= 3)
                {
                    ultimaConsulta = DateTime.Now;
                    canal.Enviar("NAOLIDAS|" + apelido);
                    if (!aguardandoLista) SolicitarLista();
                }

                if ((DateTime.Now - ultimaConsultaUsuarios).TotalSeconds >= 5)
                {
                    if (aguardandoUsuarios && !abrirSeletorAdicionarContato)
                        aguardandoUsuarios = false;
                    ConsultarUsuarios();
                }

                string resposta = canal.Receber();
                if (resposta == null) return;

                if (resposta.StartsWith("NOVA_MENSAGEM|"))
                {
                    string remetente =
                        resposta.Substring("NOVA_MENSAGEM|".Length).Trim();

                    if (!string.IsNullOrWhiteSpace(remetente))
                    {
                       
                        if (string.Equals(
                            remetente,
                            ObterContatoSelecionado(),
                            StringComparison.OrdinalIgnoreCase))
                        {
                            MarcarContatoLido(remetente);

                            if (aguardandoLista)
                                atualizacaoPendente = true;
                            else
                                SolicitarLista();
                        }
                        else
                        {
                            if (!notificacoesPendentes.Contains(
                                remetente,
                                StringComparer.OrdinalIgnoreCase))
                            {
                                notificacoesPendentes.Add(remetente);
                            }

                            AtualizarBotaoNotificacao();
                        }
                    }
                }
                else if (resposta.StartsWith("OK|BAIXARAUDIO|"))
                {
                    if (aguardandoAudio) ReproduzirAudio(resposta.Substring("OK|BAIXARAUDIO|".Length));
                }
                else if (resposta.StartsWith("OK|ENVIARAUDIO|") ||
                     resposta.StartsWith("OK|ENVIAR|") ||
                     resposta.StartsWith("OK|ENVIARARQUIVO|") ||
                     resposta.StartsWith("OK|EXCLUIR|") ||
                     resposta.StartsWith("OK|ENCAMINHAR|"))
                    {
                        if (aguardandoLista)
                            atualizacaoPendente = true;
                        else
                            SolicitarLista();
                    }
                else if (resposta.StartsWith("OK|LISTAR|"))
                {
                    string contato = contatoAguardando;
                    string conteudo = resposta.Substring("OK|LISTAR|".Length);
                    aguardandoLista = false; contatoAguardando = null;
                    if (contato != null)
                    {
                        string anterior;
                        if (!historicos.TryGetValue(contato, out anterior) || anterior != conteudo)
                        {
                            historicos[contato] = conteudo;
                            AtualizarMensagens(contato, conteudo);
                        }
                    }
                    bool atualizar = atualizacaoPendente || !string.Equals(contato, ObterContatoSelecionado(), StringComparison.OrdinalIgnoreCase);
                    atualizacaoPendente = false;
                    if (atualizar) SolicitarLista();
                }
                else if (resposta.StartsWith("OK|ADICIONARCONTATO|"))
                {
                    aguardandoAdicionarContato = false;

                    string[] partesContato = resposta.Split('|');
                    string contato = partesContato.Length >= 3
                        ? partesContato[2]
                        : contatoAdicionadoAguardando;

                    contatoAdicionadoAguardando = null;

                    if (!string.IsNullOrWhiteSpace(contato))
                    {
                        CriarConversa(contato, true);
                        MessageBox.Show("Contato adicionado: " + contato,
                            "Mensageiro");
                    }
                }
                else if (resposta.StartsWith("OK|NAOLIDAS|"))
                {
                    string base64 =
                        resposta.Substring("OK|NAOLIDAS|".Length);

                    string conteudo = Encoding.UTF8.GetString(
                        Convert.FromBase64String(base64));

                    notificacoesPendentes.Clear();

                    foreach (string contato in conteudo.Split(
                        new[] { '\n' },
                        StringSplitOptions.RemoveEmptyEntries))
                    {
                        string nome = contato.Trim();

                        if (!string.IsNullOrWhiteSpace(nome) &&
                            !notificacoesPendentes.Contains(
                                nome,
                                StringComparer.OrdinalIgnoreCase))
                        {
                            notificacoesPendentes.Add(nome);
                        }
                    }

                    string selecionado = ObterContatoSelecionado();
                    if (selecionado != null && notificacoesPendentes.Contains(
                        selecionado, StringComparer.OrdinalIgnoreCase))
                        MarcarContatoLido(selecionado);
                    AtualizarBotaoNotificacao();
                }
                else if (resposta.StartsWith("OK|PERFIL|"))
                {
                    AtualizarFoto(apelido, resposta.Substring("OK|PERFIL|".Length));
                }
                else if (resposta.StartsWith("OK|USUARIOS|"))
                {
                    aguardandoUsuarios = false;

                    string base64 =
                        resposta.Substring("OK|USUARIOS|".Length);

                    string conteudo =
                        Encoding.UTF8.GetString(
                            Convert.FromBase64String(base64));

                    List<ContatoItem> usuarios =
                        new List<ContatoItem>();

                    foreach (string linha in conteudo.Split(
                        new[] { '\n' },
                        StringSplitOptions.RemoveEmptyEntries))
                    {
                        string[] partes = linha.Trim().Split('|');

                        if (partes.Length == 2 || partes.Length == 3)
                        {
                            AtualizarFoto(partes[0], partes.Length == 3 ? partes[2] : "-");
                            usuarios.Add(new ContatoItem
                            {
                                Apelido = partes[0],
                                Online = partes[1] == "1"
                            });
                        }
                    }

                    usuariosDisponiveis.Clear();
                    foreach (ContatoItem usuario in usuarios)
                        usuariosDisponiveis[usuario.Apelido] = usuario;
                    AtualizarBarraContatos();

                    if (abrirSeletorAdicionarContato)
                    {
                        abrirSeletorAdicionarContato = false;

                        if (usuarios.Count == 0)
                        {
                            MessageBox.Show(
                                "Não existem outros usuários cadastrados.",
                                "Adicionar contato");

                            return;
                        }

                        ContatoItem selecionado =
                            SelecionarContatoCadastrado(usuarios);

                        if (selecionado == null)
                            return;

                        if (conversas.ContainsKey(selecionado.Apelido))
                        {
                            MessageBox.Show(
                                "Esse contato já está na sua lista.");

                            return;
                        }

                        try
                        {
                            contatoAdicionadoAguardando =
                                selecionado.Apelido;

                            aguardandoAdicionarContato = true;

                            canal.Enviar(
                                "ADICIONARCONTATO|" +
                                apelido + "|" +
                                selecionado.Apelido);
                        }
                        catch (Exception erro)
                        {
                            aguardandoAdicionarContato = false;
                            contatoAdicionadoAguardando = null;

                            MessageBox.Show(
                                "Erro ao adicionar contato: " +
                                erro.Message);
                        }

                        return;
                    }

                }

                else if (resposta.StartsWith("ERRO|"))
                {
                    aguardandoAudio = false;
                    abrirSeletorAdicionarContato = false;
                    if (aguardandoLista) { aguardandoLista = false; contatoAguardando = null; }
                    if (aguardandoUsuarios) aguardandoUsuarios = false;
                    if (aguardandoAdicionarContato)
                    {
                        aguardandoAdicionarContato = false;
                        contatoAdicionadoAguardando = null;
                    }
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



        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keyData == Keys.Escape && gravador != null)
            {
                FinalizarAudio(false);
                return true;
            }
            if (txtBuscaContato.Focused || listaContatos.Focused)
            {
                if (keyData == Keys.Enter)
                {
                    if (listaContatos.SelectedItem == null && listaContatos.Items.Count > 0)
                        listaContatos.SelectedIndex = 0;
                    txtMensagem.Focus();
                    return true;
                }
                return base.ProcessCmdKey(ref msg, keyData);
            }

            if (keyData == Keys.Enter)
            {
                if (!string.IsNullOrWhiteSpace(txtMensagem.Text))
                {
                    btnEnviar_Click(this, EventArgs.Empty);
                }

                txtMensagem.Focus();
                return true;
            }


            if (keyData == Keys.Tab)
            {
                if (tabConversas.TabPages.Count > 0)
                {
                    int atual = tabConversas.SelectedIndex;
                    int proximo = (atual + 1) % tabConversas.TabPages.Count;

                    tabConversas.SelectedIndex = proximo;
                }

                txtMensagem.Focus();
                return true;
            }


            if (keyData == (Keys.Shift | Keys.Tab))
            {
                if (tabConversas.TabPages.Count > 0)
                {
                    int atual = tabConversas.SelectedIndex;
                    int anterior = (atual - 1 + tabConversas.TabPages.Count)
                        % tabConversas.TabPages.Count;

                    tabConversas.SelectedIndex = anterior;
                }

                txtMensagem.Focus();
                return true;
            }

            return base.ProcessCmdKey(ref msg, keyData);
        }


        private void AtualizarBotaoNotificacao()
        {
            int quantidade = notificacoesPendentes.Count;

            btnNotificacoes.Visible = quantidade > 0;
            btnNotificacoes.Enabled = quantidade > 0;

            btnNotificacoes.BackColor = Color.LimeGreen;
            btnNotificacoes.ForeColor = Color.White;

            btnNotificacoes.Text = "● " + quantidade;

            btnNotificacoes.TextAlign = ContentAlignment.MiddleCenter;
            AtualizarBarraContatos();
        }

        private void BtnNotificacoes_Click(object sender, EventArgs e)
        {
            if (notificacoesPendentes.Count == 0)
                return;

            string contato = notificacoesPendentes[0];

            MarcarContatoLido(contato);

            AbrirConversa(contato);

            AtualizarBotaoNotificacao();
        }

        private void MarcarContatoLido(string contato)
        {
            if (string.IsNullOrWhiteSpace(contato))
                return;

            notificacoesPendentes.RemoveAll(c =>
                string.Equals(
                    c,
                    contato,
                    StringComparison.OrdinalIgnoreCase));

            AtualizarBotaoNotificacao();

            try
            {
                canal.Enviar(
                    "LIDA|" + apelido + "|" + contato);
            }
            catch{}
        }
        private void BtnConfiguracoes_Click(object sender, EventArgs e)
        {
            ContextMenuStrip menu = new ContextMenuStrip();

            ToolStripMenuItem itemCores =
                new ToolStripMenuItem("Personalizar cores");

            for (int i = 0; i < coresBaloes.Length; i++)
            {
                int indice = i;

                ToolStripMenuItem itemCor =
                    new ToolStripMenuItem("Cor " + (i + 1));

                itemCor.BackColor = coresBaloes[i];
                itemCor.Checked = indiceCor == i;

                itemCor.Click += (s, args) =>
                {
                    indiceCor = indice;
                    SalvarCor();
                    AplicarTema();
                    historicos.Clear();
                    RecarregarConversaSelecionada();
                };

                itemCores.DropDownItems.Add(itemCor);
            }

            ToolStripMenuItem itemAdicionar =
                new ToolStripMenuItem("Adicionar contato");

            itemAdicionar.Click += (s, args) =>
            {
                if (aguardandoUsuarios || aguardandoAdicionarContato)
                {
                    MessageBox.Show("Aguarde a solicitação anterior.");
                    return;
                }

                try
                {
                    abrirSeletorAdicionarContato = true;
                    aguardandoUsuarios = true;

                    canal.Enviar("USUARIOS|" + apelido);
                }
                catch (Exception erro)
                {
                    aguardandoUsuarios = false;
                    abrirSeletorAdicionarContato = false;

                    MessageBox.Show(
                        "Não foi possível carregar os usuários: " +
                        erro.Message);
                }
            };

            ToolStripMenuItem itemHistorico =
                new ToolStripMenuItem("Histórico em tabela");
            itemHistorico.Click += (s, args) => MostrarHistoricoTabela();

            menu.Items.Add(itemCores);
            menu.Items.Add("Trocar foto de perfil", null, (s, args) => TrocarFoto());
            menu.Items.Add(itemHistorico);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(itemAdicionar);

            menu.Show(btnConfiguracoes,
                new Point(0, btnConfiguracoes.Height));
        }


        private void MostrarHistoricoTabela()
        {
            string contato = ObterContatoSelecionado();
            string conteudo;
            if (contato == null || !historicos.TryGetValue(contato, out conteudo))
            {
                MessageBox.Show("Selecione uma conversa e aguarde o histórico carregar.");
                return;
            }

            using (Form janela = new Form())
            using (DataGridView tabela = new DataGridView())
            {
                janela.Text = "Histórico - " + contato;
                janela.StartPosition = FormStartPosition.CenterParent;
                janela.ClientSize = new Size(760, 430);
                tabela.Dock = DockStyle.Fill;
                tabela.ReadOnly = true;
                tabela.AllowUserToAddRows = false;
                tabela.AllowUserToDeleteRows = false;
                tabela.RowHeadersVisible = false;
                tabela.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
                tabela.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
                tabela.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                tabela.Columns.Add("Hora", "Hora");
                tabela.Columns.Add("Autor", "Autor");
                tabela.Columns.Add("Conteudo", "Conteúdo");
                tabela.Columns[2].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;

                MatchCollection registros = Regex.Matches(conteudo,
                    @"(?m)^\d{2}:\d{2} - .*?(?=^\d{2}:\d{2} - |\z)",
                    RegexOptions.Singleline);
                foreach (Match registro in registros)
                {
                    Match partes = Regex.Match(registro.Value.TrimEnd('\r', '\n'),
                        @"^(\d{2}:\d{2}) - (.*?): (.*)$", RegexOptions.Singleline);
                    if (!partes.Success) continue;

                    string texto = Regex.Replace(partes.Groups[3].Value,
                        @"\s*\[MSGID:[a-fA-F0-9]+\]", "");
                    tabela.Rows.Add(partes.Groups[1].Value, partes.Groups[2].Value, texto);
                }

                janela.Controls.Add(tabela);
                janela.ShowDialog(this);
            }
        }

        private ContatoItem SelecionarContatoCadastrado(
            List<ContatoItem> usuarios)
        {
            using (Form janela = new Form())
            using (ListBox lista = new ListBox())
            using (Label rotulo = new Label())
            using (Button confirmar = new Button())
            using (Button cancelar = new Button())
            {
                janela.Text = "Adicionar contato";
                janela.FormBorderStyle = FormBorderStyle.FixedDialog;
                janela.StartPosition = FormStartPosition.CenterParent;
                janela.ClientSize = new Size(350, 330);
                janela.MinimizeBox = false;
                janela.MaximizeBox = false;
                janela.ShowInTaskbar = false;

                rotulo.Text = "Selecione um usuário cadastrado:";
                rotulo.Location = new Point(12, 12);
                rotulo.AutoSize = true;

                lista.Location = new Point(12, 40);
                lista.Size = new Size(326, 225);
                lista.SelectionMode = SelectionMode.One;
                lista.DisplayMember = null;

                foreach (ContatoItem usuario in usuarios)
                {
                    lista.Items.Add(usuario);
                }

                confirmar.Text = "Adicionar";
                confirmar.Location = new Point(150, 280);
                confirmar.Size = new Size(85, 30);
                confirmar.DialogResult = DialogResult.OK;

                cancelar.Text = "Cancelar";
                cancelar.Location = new Point(245, 280);
                cancelar.Size = new Size(90, 30);
                cancelar.DialogResult = DialogResult.Cancel;

                janela.Controls.Add(rotulo);
                janela.Controls.Add(lista);
                janela.Controls.Add(confirmar);
                janela.Controls.Add(cancelar);

                janela.AcceptButton = confirmar;
                janela.CancelButton = cancelar;

                if (janela.ShowDialog(this) != DialogResult.OK)
                    return null;

                return lista.SelectedItem as ContatoItem;
            }
        }

        private string ObterCaminhoCor() { return Path.Combine(ObterPastaDados(), "cor_baloes_" + Convert.ToBase64String(Encoding.UTF8.GetBytes(apelido)).Replace("/", "_").Replace("+", "-").Replace("=", "") + ".txt"); }
        private void CarregarCor() { try { string p = ObterCaminhoCor(); if (File.Exists(p)) { int valor; if (int.TryParse(File.ReadAllText(p), out valor) && valor >= 0 && valor < coresBaloes.Length) indiceCor = valor; } } catch { indiceCor = 0; } }
        private void SalvarCor() { try { File.WriteAllText(ObterCaminhoCor(), indiceCor.ToString()); } catch (Exception erro) { MessageBox.Show("Não foi possível salvar a cor: " + erro.Message); } }
        private void RecarregarConversaSelecionada() { string contato = ObterContatoSelecionado(); if (contato != null) SolicitarLista(); }


        private void FrmChat_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (encerrando) return;
            encerrando = true;
            FinalizarAudio(false);
            timerAudio.Dispose();
            PararReproducao();
            if (temporizador != null) temporizador.Stop();
            try { if (canal != null) canal.Enviar("SAIR|" + apelido); } catch { }
            try { (canal as IDisposable)?.Dispose(); } catch { }
            foreach (Image foto in fotos.Values) foto.Dispose();
            fotos.Clear();
            if (btnPerfil.Image != null) { btnPerfil.Image.Dispose(); btnPerfil.Image = null; }
        }

        private void pnlTitulo_Paint(object sender, PaintEventArgs e)
        {

        }

        private void lblTitulo_Click(object sender, EventArgs e)
        {

        }
    }
}
