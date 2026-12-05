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
        private string pastaTeste;
        private ServidorMensageiro servidor;
        private ServicoDeHistorico historico;

        [TestInitialize]
        public void Preparar()
        {
            // Isolamento: não mexer em usuarios.txt nem no histórico real do aluno.
            pastaTeste = Path.Combine(Path.GetTempPath(),
                "MensageiroIF_Tests_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pastaTeste);

            var usuarios = new GerenciadorDeUsuarios(
                Path.Combine(pastaTeste, "usuarios.txt"));
            historico = new ServicoDeHistorico(new RepositorioEmMemoria());
            servidor = new ServidorMensageiro(usuarios, historico, pastaTeste);
        }

        [TestCleanup]
        public void Limpar()
        {
            if (!string.IsNullOrEmpty(pastaTeste) && Directory.Exists(pastaTeste))
                Directory.Delete(pastaTeste, true);
        }

        private static string LinhaEnvio(string origem, string destino, string texto)
        {
            string data = new DateTime(2026, 10, 14, 9, 12, 0,
                DateTimeKind.Utc).ToString("o", CultureInfo.InvariantCulture);
            return "ENVIAR|" + origem + "|" + destino + "|" + data + "|" + texto;
        }

        [TestMethod]
        public void Enviar_ComRemetenteAutenticado_ArmazenaNoDestinoCorreto()
        {
            Assert.AreEqual("OK|LOGIN|ana", servidor.Processar("LOGIN|ana"));
            Assert.AreEqual("OK|LOGIN|bruno", servidor.Processar("LOGIN|bruno"));

            string resposta = servidor.Processar(LinhaEnvio("ana", "bruno", "Oi"));
            StringAssert.StartsWith(resposta, "OK|ENVIAR|");

            var mensagens = historico.Listar().OfType<MensagemTexto>().ToList();
            Assert.AreEqual(1, mensagens.Count);
            Assert.AreEqual("ana", mensagens[0].Remetente.Apelido);
            Assert.AreEqual("bruno", mensagens[0].Destinatario.Apelido);
        }

        [TestMethod]
        public void Enviar_ComRemetenteOffline_Recusa()
        {
            servidor.Processar("LOGIN|bruno");
            Assert.AreEqual("ERRO|REMETENTE_NAO_CONECTADO",
                servidor.Processar(LinhaEnvio("ana", "bruno", "Oi")));
            Assert.AreEqual(0, historico.Listar().OfType<MensagemTexto>().Count());
        }

        [TestMethod]
        public void Listar_DeUmaConversa_NaoMostraMensagensDeOutra()
        {
            servidor.Processar("LOGIN|ana");
            servidor.Processar("LOGIN|bruno");
            servidor.Processar("LOGIN|carla");

            servidor.Processar(LinhaEnvio("ana", "bruno", "para-bruno"));
            servidor.Processar(LinhaEnvio("ana", "carla", "para-carla"));

            string resposta = servidor.Processar("LISTAR|ana|bruno");
            StringAssert.Contains(resposta, "para-bruno");
            Assert.IsFalse(resposta.Contains("para-carla"));
        }

        [TestMethod]
        public void Conversa_ComRemetenteForaDaConversa_Recusa()
        {
            var ana = new Usuario("ana");
            var bruno = new Usuario("bruno");
            var carla = new Usuario("carla");
            var conversa = new Conversa(ana, bruno);

            Assert.ThrowsException<InvalidOperationException>(
                () => conversa.Enviar(carla, "Não sou participante"));
            Assert.AreEqual(0, conversa.ObterMensagens().Count);
        }
    }
}
