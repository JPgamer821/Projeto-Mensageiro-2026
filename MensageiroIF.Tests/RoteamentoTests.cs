using System;
using System.Globalization;
using System.IO;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Projeto_Mensageiro___LP2.Classes;
using Projeto_Mensageiro___LP2.Servidor;

namespace MensageiroIF.Tests
{
    [TestClass]
    public class RoteamentoTests
    {
        private string pastaTemporaria;
        private ServidorMensageiro servidor;
        private ServicoDeHistorico historico;

        [TestInitialize]
        public void Preparar()
        {
            // Usa arquivos temporarios, sem alterar os dados reais dos alunos.
            pastaTemporaria = Path.Combine(
                Path.GetTempPath(), "MensageiroIF_Tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pastaTemporaria);

            var usuarios = new GerenciadorDeUsuarios(
                Path.Combine(pastaTemporaria, "usuarios.txt"));
            historico = new ServicoDeHistorico(new RepositorioEmMemoria());
            servidor = new ServidorMensageiro(usuarios, historico, pastaTemporaria);
        }

        [TestCleanup]
        public void Limpar()
        {
            if (Directory.Exists(pastaTemporaria))
                Directory.Delete(pastaTemporaria, true);
        }

        private static string ComandoEnviar(string origem, string destino, string texto)
        {
            string data = new DateTime(2026, 11, 4, 9, 30, 0, DateTimeKind.Utc)
                .ToString("o", CultureInfo.InvariantCulture);
            return "ENVIAR|" + origem + "|" + destino + "|" + data + "|" + texto;
        }

        private static string CriarFoto()
        {
            using (var bitmap = new System.Drawing.Bitmap(96, 96))
            using (var fluxo = new MemoryStream())
            {
                bitmap.Save(fluxo, System.Drawing.Imaging.ImageFormat.Png);
                return Convert.ToBase64String(fluxo.ToArray());
            }
        }

        [TestMethod]
        public void Perfil_SalvaEOutroUsuarioRecebeFoto()
        {
            servidor.Processar("LOGIN|joao");
            servidor.Processar("LOGIN|maria");
            string resposta = servidor.Processar("PERFIL|joao|" + CriarFoto());
            StringAssert.StartsWith(resposta, "OK|PERFIL|");
            string codigo = resposta.Substring("OK|PERFIL|".Length);
            Assert.AreNotEqual("-", codigo);
            string lista = servidor.Processar("USUARIOS|maria");
            string dados = System.Text.Encoding.UTF8.GetString(
                Convert.FromBase64String(lista.Substring("OK|USUARIOS|".Length)));
            StringAssert.Contains(dados, "joao|1|" + codigo);
        }

        [TestMethod]
        public void Perfil_PersisteAposReiniciarERemove()
        {
            servidor.Processar("LOGIN|joao");
            string foto = servidor.Processar("PERFIL|joao|" + CriarFoto());
            var usuarios = new GerenciadorDeUsuarios(Path.Combine(pastaTemporaria, "usuarios.txt"));
            var novoServidor = new ServidorMensageiro(usuarios, historico, pastaTemporaria);
            novoServidor.Processar("LOGIN|joao");
            Assert.AreEqual(foto, novoServidor.Processar("PERFIL|joao"));
            Assert.AreEqual("OK|PERFIL|-", novoServidor.Processar("PERFIL|joao|-"));
            Assert.AreEqual("OK|PERFIL|-", novoServidor.Processar("PERFIL|joao"));
        }

        [TestMethod]
        public void Perfil_RecusaFotoInvalidaESemLogin()
        {
            Assert.AreEqual("ERRO|USUARIO_NAO_CONECTADO",
                servidor.Processar("PERFIL|joao|" + CriarFoto()));
            servidor.Processar("LOGIN|joao");
            Assert.AreEqual("ERRO|FOTO_INVALIDA", servidor.Processar("PERFIL|joao|%%%"));
            Assert.AreEqual("ERRO|FOTO_INVALIDA", servidor.Processar("PERFIL|joao|YWJj"));
            Assert.AreEqual("OK|PERFIL|-", servidor.Processar("PERFIL|joao"));
        }

        [TestMethod]
        public void LoginValido_ConectaUsuario()
        {
            Assert.AreEqual("OK|LOGIN|joao", servidor.Processar("LOGIN|joao"));
        }

        [TestMethod]
        public void LoginRepetido_RecusaSegundaConexao()
        {
            servidor.Processar("LOGIN|joao");
            Assert.AreEqual("ERRO|USUARIO_JA_ONLINE",
                servidor.Processar("LOGIN|joao"));
        }

        [TestMethod]
        public void EnvioValido_SalvaComDestinatarioCorreto()
        {
            servidor.Processar("LOGIN|joao");
            servidor.Processar("LOGIN|maria");

            StringAssert.StartsWith(
                servidor.Processar(ComandoEnviar("joao", "maria", "Oi")),
                "OK|ENVIAR|");

            var mensagens = historico.Listar().OfType<MensagemTexto>().ToList();
            Assert.AreEqual(1, mensagens.Count);
            Assert.AreEqual("joao", mensagens[0].Remetente.Apelido);
            Assert.AreEqual("maria", mensagens[0].Destinatario.Apelido);
            Assert.AreEqual("Oi", mensagens[0].Conteudo);
        }

        [TestMethod]
        public void DestinatarioInexistente_NaoCadastraNemSalva()
        {
            servidor.Processar("LOGIN|joao");

            Assert.AreEqual("ERRO|DESTINATARIO_INEXISTENTE",
                servidor.Processar(ComandoEnviar("joao", "desconhecido", "Oi")));
            Assert.AreEqual(0, historico.Listar().OfType<MensagemTexto>().Count());
            Assert.AreEqual("ERRO|DESTINATARIO_INEXISTENTE",
                servidor.Processar("ADICIONARCONTATO|joao|desconhecido"));
        }

        [TestMethod]
        public void DestinatarioOfflineCadastrado_RecebeMensagem()
        {
            servidor.Processar("LOGIN|joao");
            servidor.Processar("LOGIN|maria");
            servidor.Processar("SAIR|maria");
            StringAssert.StartsWith(
                servidor.Processar(ComandoEnviar("joao", "maria", "Oi")),
                "OK|ENVIAR|");
            servidor.Processar("LOGIN|maria");
            StringAssert.Contains(servidor.Processar("LISTAR|maria|joao"), "Oi");
        }

        [TestMethod]
        public void AvisosDeEntradaESaida_SaoRegistrados()
        {
            servidor.Processar("LOGIN|joao");
            servidor.Processar("LOGIN|maria");
            servidor.Processar("SAIR|maria");
            string resposta = servidor.Processar("LISTAR|joao");
            StringAssert.Contains(resposta, "maria entrou no sistema.");
            StringAssert.Contains(resposta, "maria saiu do sistema.");
        }

        [TestMethod]
        public void ProtocoloInvalido_NaoInterrompeServidor()
        {
            StringAssert.StartsWith(servidor.Processar(null), "ERRO|PROTOCOLO_INVALIDO");
            StringAssert.StartsWith(servidor.Processar("ENVIAR|joao"), "ERRO|PROTOCOLO_INVALIDO");
            Assert.AreEqual("OK|LOGIN|joao", servidor.Processar("LOGIN|joao"));
        }

        [TestMethod]
        public void RemetenteDesconectado_NaoConsegueEnviar()
        {
            servidor.Processar("LOGIN|maria");
            Assert.AreEqual("ERRO|REMETENTE_NAO_CONECTADO",
                servidor.Processar(ComandoEnviar("joao", "maria", "Oi")));
            Assert.AreEqual(0, historico.Listar().OfType<MensagemTexto>().Count());
        }

        [TestMethod]
        public void HistoricoDeUmaConversa_NaoIncluiOutra()
        {
            servidor.Processar("LOGIN|joao");
            servidor.Processar("LOGIN|maria");
            servidor.Processar("LOGIN|ana");

            servidor.Processar(ComandoEnviar("joao", "maria", "mensagem-para-maria"));
            servidor.Processar(ComandoEnviar("joao", "ana", "mensagem-para-ana"));

            string resposta = servidor.Processar("LISTAR|joao|maria");
            StringAssert.Contains(resposta, "mensagem-para-maria");
            Assert.IsFalse(resposta.Contains("mensagem-para-ana"));
        }

        [TestMethod]
        public void Sair_DesconectaUsuario()
        {
            servidor.Processar("LOGIN|joao");
            Assert.AreEqual("OK|SAIR|joao", servidor.Processar("SAIR|joao"));
            Assert.AreEqual("ERRO|USUARIO_NAO_CONECTADO",
                servidor.Processar("LISTAR|joao"));
        }

        [TestMethod]
        public void UsuarioForaDaConversa_NaoPodeEnviar()
        {
            var joao = new Usuario("joao");
            var maria = new Usuario("maria");
            var ana = new Usuario("ana");
            var conversa = new Conversa(joao, maria);

            Assert.ThrowsException<InvalidOperationException>(
                () => conversa.Enviar(ana, "Mensagem indevida"));
            Assert.AreEqual(0, conversa.ObterMensagens().Count);
        }
    }
}
