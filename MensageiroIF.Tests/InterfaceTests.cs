using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using ClienteMensageiro;
using ComunicacaoCompartilhada;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace MensageiroIF.Tests
{
    [TestClass]
    public class InterfaceTests
    {
        private class CanalSimulado : ICanalDeComunicacao
        {
            private readonly Queue<string> respostas = new Queue<string>();
            public readonly List<string> Enviados = new List<string>();
            private string foto;
            private readonly string fotoContato;

            public CanalSimulado(string imagem)
            {
                foto = imagem;
                fotoContato = imagem;
            }

            public void Enviar(string mensagem)
            {
                Enviados.Add(mensagem);
                string[] campos = mensagem.Split('|');
                switch (campos[0])
                {
                    case "USUARIOS":
                        respostas.Enqueue("OK|USUARIOS|" + Convert.ToBase64String(
                            Encoding.UTF8.GetBytes("Ana|1|" + fotoContato + "\nBruno|1|-\nCarla|0|-")));
                        break;
                    case "NAOLIDAS":
                        respostas.Enqueue("OK|NAOLIDAS|" + Convert.ToBase64String(Encoding.UTF8.GetBytes("Bruno")));
                        break;
                    case "PERFIL":
                        if (campos.Length == 3) foto = campos[2];
                        respostas.Enqueue("OK|PERFIL|" + foto);
                        break;
                    case "LISTAR":
                        respostas.Enqueue("OK|LISTAR|16:42 - " + campos[2] + ": Oi! Tudo certo com o projeto? [MSGID:aaa]\n16:43 - Demo: Sim, vamos testar as mensagens. [MSGID:bbb]\n16:44 - Ana: Mensagem de voz [AUDIO:2] [MSGID:ccc]");
                        break;
                    case "ENVIARAUDIO":
                        respostas.Enqueue("OK|ENVIARAUDIO|Audio registrado.");
                        break;
                    case "ENVIAR":
                        respostas.Enqueue("OK|ENVIAR|Mensagem registrada.");
                        break;
                    case "LIDA":
                        respostas.Enqueue("OK|LIDA|" + campos[2]);
                        break;
                }
            }

            public string Receber()
            {
                return respostas.Count == 0 ? null : respostas.Dequeue();
            }
        }

        private static T Campo<T>(FrmChat form, string nome)
        {
            return (T)typeof(FrmChat).GetField(nome,
                BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
        }

        private static void Chamar(FrmChat form, string nome, params object[] args)
        {
            typeof(FrmChat).GetMethod(nome, BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(form, args);
        }

        private static void Processar(FrmChat form)
        {
            for (int i = 0; i < 12; i++)
                Chamar(form, "Temporizador_Tick", null, EventArgs.Empty);
        }

        private static string Foto()
        {
            using (var imagem = new Bitmap(96, 96))
            using (var g = Graphics.FromImage(imagem))
            using (var fluxo = new MemoryStream())
            {
                g.Clear(Color.SteelBlue);
                using (var pincel = new SolidBrush(Color.White))
                {
                    g.FillEllipse(pincel, 33, 15, 30, 30);
                    g.FillEllipse(pincel, 19, 51, 58, 42);
                }
                imagem.Save(fluxo, ImageFormat.Png);
                return Convert.ToBase64String(fluxo.ToArray());
            }
        }

        [TestMethod]
        public void Login_ExibeOsDoisCanaisECaptura()
        {
            Exception falha = null;
            var thread = new Thread(() =>
            {
                try
                {
                    using (var form = new FrmLogin())
                    {
                        form.Show();
                        Application.DoEvents();
                        var seletor = (ComboBox)typeof(FrmLogin).GetField("cboCanal",
                            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
                        Assert.AreEqual("Pasta compartilhada", seletor.Items[0].ToString());
                        Assert.AreEqual("TCP", seletor.Items[1].ToString());
                        Assert.AreEqual(0, seletor.SelectedIndex);
                        seletor.SelectedIndex = 1;
                        Assert.AreEqual("TCP", seletor.Text);

                        var campo = (TextBox)typeof(FrmLogin).GetField("txtApelido",
                            BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
                        campo.Text = "Demo";
                        string pasta = Environment.GetEnvironmentVariable("MENSAGEIRO_CAPTURA");
                        if (!string.IsNullOrWhiteSpace(pasta))
                        {
                            Directory.CreateDirectory(pasta);
                            using (var bitmap = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
                            {
                                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.ClientSize));
                                bitmap.Save(Path.Combine(pasta, "login_tcp.png"), ImageFormat.Png);
                                seletor.SelectedIndex = 0;
                                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.ClientSize));
                                bitmap.Save(Path.Combine(pasta, "login_pasta.png"), ImageFormat.Png);
                            }
                        }
                        form.Close();
                    }
                }
                catch (Exception erro) { falha = erro; }
            });
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            Assert.IsTrue(thread.Join(30000), "A tela de login não concluiu o teste.");
            if (falha != null) Assert.Fail(falha.ToString());
        }

        [TestMethod]
        public void Chat_ContatosBuscaEnvioEFoto()
        {
            Exception falha = null;
            var thread = new Thread(() =>
            {
                try
                {
                    string foto = Foto();
                    var canal = new CanalSimulado(foto);
                    using (var form = new FrmChat("Demo", canal))
                    {
                        Campo<System.Windows.Forms.Timer>(form, "temporizador").Stop();
                        form.Show();
                        Application.DoEvents();
                        Processar(form);

                        var lista = Campo<ListBox>(form, "listaContatos");
                        var busca = Campo<TextBox>(form, "txtBuscaContato");
                        Assert.AreEqual(3, lista.Items.Count);
                        busca.Text = "Ana";
                        Assert.AreEqual(1, lista.Items.Count);
                        lista.SelectedIndex = 0;
                        busca.Clear();
                        Processar(form);

                        Assert.AreEqual("Ana", Campo<TabControl>(form, "tabConversas").SelectedTab.Text);
                        Assert.IsNotNull(Campo<Button>(form, "btnPerfil").Image);

                        Campo<TextBox>(form, "txtMensagem").Text = "Mensagem de teste";
                        Chamar(form, "btnEnviar_Click", null, EventArgs.Empty);
                        Assert.IsTrue(canal.Enviados.Exists(c => c.StartsWith("ENVIAR|Demo|Ana|")));
                        Processar(form);

                        Chamar(form, "EnviarAudio", "Ana", AudioTests.CriarWav(2));
                        Assert.IsTrue(canal.Enviados.Exists(c => c.StartsWith("ENVIARAUDIO|Demo|Ana|")));
                        Processar(form);
                        Chamar(form, "SolicitarAudio", "ccc");
                        Assert.IsTrue(canal.Enviados.Contains("BAIXARAUDIO|Demo|ccc"));

                        Chamar(form, "EnviarFoto", foto);
                        Assert.IsTrue(canal.Enviados.Contains("PERFIL|Demo|" + foto));
                        Processar(form);
                        Application.DoEvents();

                        string pasta = Environment.GetEnvironmentVariable("MENSAGEIRO_CAPTURA");
                        if (!string.IsNullOrWhiteSpace(pasta))
                        {
                            Directory.CreateDirectory(pasta);
                            using (var bitmap = new Bitmap(form.ClientSize.Width, form.ClientSize.Height))
                            {
                                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, form.ClientSize));
                                bitmap.Save(Path.Combine(pasta, "mensageiro.png"), ImageFormat.Png);
                            }
                        }

                        Chamar(form, "EnviarFoto", "-");
                        Processar(form);
                        Assert.IsFalse(Campo<Dictionary<string, Image>>(form, "fotos").ContainsKey("Demo"));
                        form.Close();
                    }
                }
                catch (Exception erro) { falha = erro; }
            });
            thread.IsBackground = true;
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
            Assert.IsTrue(thread.Join(30000), "A interface não concluiu o teste.");
            if (falha != null) Assert.Fail(falha.ToString());
        }
    }
}
