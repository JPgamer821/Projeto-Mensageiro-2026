using System;
using System.IO;
using System.Linq;
using System.Text;
using ComunicacaoCompartilhada;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Projeto_Mensageiro___LP2.Classes;
using Projeto_Mensageiro___LP2.Servidor;

namespace MensageiroIF.Tests
{
    [TestClass]
    public class AudioTests
    {
        private string pasta;
        private ServicoDeHistorico historico;
        private ServidorMensageiro servidor;

        [TestInitialize]
        public void Preparar()
        {
            pasta = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pasta);
            historico = new ServicoDeHistorico(new RepositorioEmArquivo(Path.Combine(pasta, "historico.txt")));
            servidor = new ServidorMensageiro(new GerenciadorDeUsuarios(Path.Combine(pasta, "usuarios.txt")), historico, pasta);
            foreach (string nome in new[] { "joao", "ana", "bruno" })
                servidor.Processar("LOGIN|" + nome);
        }

        [TestCleanup]
        public void Limpar() { Directory.Delete(pasta, true); }

        internal static byte[] CriarWav(int segundos)
        {
            int bytes = 32000 * segundos;
            using (var fluxo = new MemoryStream())
            using (var w = new BinaryWriter(fluxo))
            {
                w.Write(Encoding.ASCII.GetBytes("RIFF"));
                w.Write(36 + bytes);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
                w.Write(16);
                w.Write((short)1);
                w.Write((short)1);
                w.Write(16000);
                w.Write(32000);
                w.Write((short)2);
                w.Write((short)16);
                w.Write(Encoding.ASCII.GetBytes("data"));
                w.Write(bytes);
                w.Write(new byte[bytes]);
                return fluxo.ToArray();
            }
        }

        private string Enviar(byte[] dados, string destino = "ana")
        {
            return servidor.Processar("ENVIARAUDIO|joao|" + destino + "|" +
                DateTime.UtcNow.ToString("o") + "|" + Convert.ToBase64String(dados));
        }

        [TestMethod]
        public void WavValido_TemDuracaoCalculada()
        {
            int segundos;
            Assert.IsTrue(FormatoAudio.TentarDuracao(CriarWav(2), out segundos));
            Assert.AreEqual(2, segundos);
        }

        [TestMethod]
        public void AudioInvalidoOuLongo_NaoSalva()
        {
            Assert.AreEqual("ERRO|AUDIO_INVALIDO", Enviar(new byte[] { 1, 2, 3 }));
            Assert.AreEqual("ERRO|AUDIO_INVALIDO", Enviar(CriarWav(31)));
            Assert.AreEqual(0, historico.Listar().OfType<MensagemAudio>().Count());
        }

        [TestMethod]
        public void Audio_PersisteEEntraNoRelatorio()
        {
            StringAssert.StartsWith(Enviar(CriarWav(2)), "OK|ENVIARAUDIO|");
            var mensagem = new RepositorioEmArquivo(Path.Combine(pasta, "historico.txt"))
                .Listar().OfType<MensagemAudio>().Single();
            Assert.AreEqual(2, mensagem.DuracaoSegundos);
            StringAssert.Contains(servidor.Processar("LISTAR|ana|joao"), "[AUDIO:2]");
            Assert.AreEqual(1, RelatoriosLinq.MensagensPorTipo(historico.Listar()).Single(x => x.Tipo == "Audio").Total);
        }

        [TestMethod]
        public void Audio_DownloadSomenteDosParticipantes()
        {
            byte[] dados = CriarWav(1);
            Enviar(dados);
            string id = historico.Listar().OfType<MensagemAudio>().Single().Id;
            Assert.AreEqual("OK|BAIXARAUDIO|" + Convert.ToBase64String(dados),
                servidor.Processar("BAIXARAUDIO|ana|" + id));
            Assert.AreEqual("ERRO|SEM_PERMISSAO_PARA_AUDIO", servidor.Processar("BAIXARAUDIO|bruno|" + id));
            Assert.AreEqual("ERRO|DESTINATARIO_INEXISTENTE", Enviar(dados, "desconhecido"));
        }

        [TestMethod]
        public void Audio_EncaminharPreservaTipoEArquivo()
        {
            Enviar(CriarWav(1));
            var original = historico.Listar().OfType<MensagemAudio>().Single();
            StringAssert.StartsWith(servidor.Processar("ENCAMINHAR|ana|bruno|" + original.Id), "OK|ENCAMINHAR|");
            var copia = historico.Listar().OfType<MensagemAudio>().Single(m => m.Id != original.Id);
            Assert.AreEqual(original.IdentificadorArquivo, copia.IdentificadorArquivo);
            Assert.AreEqual(original.DuracaoSegundos, copia.DuracaoSegundos);
            StringAssert.StartsWith(servidor.Processar("BAIXARAUDIO|bruno|" + copia.Id), "OK|BAIXARAUDIO|");
        }
    }
}
