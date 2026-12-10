using System;
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Projeto_Mensageiro___LP2.Comunicacao;

namespace MensageiroIF.Tests
{
    [TestClass]
    public class AnalisadorProtocoloTests
    {
        private static string Data()
        {
            return new DateTime(2026, 11, 4, 9, 30, 0, DateTimeKind.Utc)
                .ToString("o", CultureInfo.InvariantCulture);
        }

        [TestMethod]
        public void LoginValido_ExtraiApelido()
        {
            var comando = AnalisadorProtocolo.Analisar("LOGIN|joao");
            Assert.AreEqual(TipoComando.Login, comando.Tipo);
            Assert.AreEqual("joao", comando.Apelido);
        }

        [TestMethod]
        public void LoginVazio_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar("LOGIN|"));
        }

        [TestMethod]
        public void LinhaEmBranco_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar("  "));
        }

        [TestMethod]
        public void ComandoDesconhecido_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar("APAGARTUDO|joao"));
        }

        [TestMethod]
        public void EnviarValido_ExtraiRemetenteDestinatarioEConteudo()
        {
            var comando = AnalisadorProtocolo.Analisar(
                "ENVIAR|joao|maria|" + Data() + "|Bom dia");
            Assert.AreEqual(TipoComando.Enviar, comando.Tipo);
            Assert.AreEqual("joao", comando.Remetente);
            Assert.AreEqual("maria", comando.Destinatario);
            Assert.AreEqual("Bom dia", comando.Texto);
            Assert.IsTrue(comando.DataHora.HasValue);
        }

        [TestMethod]
        public void EnviarIncompleto_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar("ENVIAR|joao|maria"));
        }

        [TestMethod]
        public void EnviarComDataInvalida_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar(
                    "ENVIAR|joao|maria|ontem|Oi"));
        }

        [TestMethod]
        public void EnviarComTextoVazio_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar(
                    "ENVIAR|joao|maria|" + Data() + "|"));
        }

        [TestMethod]
        public void TextoCodificado_PreservaBarraPorcentagemEQuebras()
        {
            const string texto = "Oi | 100%\nTudo bem?";
            string codificado = AnalisadorProtocolo.CodificarTexto(texto);
            var comando = AnalisadorProtocolo.Analisar(
                "ENVIAR|joao|maria|" + Data() + "|" + codificado);

            Assert.AreEqual(texto, comando.Texto);
        }

        [TestMethod]
        public void EscapeInvalido_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.DecodificarTexto("teste%ZZ"));
        }

        [TestMethod]
        public void ListarComContato_InterpretaCampos()
        {
            var comando = AnalisadorProtocolo.Analisar("LISTAR|joao|maria");
            Assert.AreEqual(TipoComando.Listar, comando.Tipo);
            Assert.AreEqual("joao", comando.Apelido);
            Assert.AreEqual("maria", comando.Destinatario);
        }

        [TestMethod]
        public void ListarSemContato_Aceita()
        {
            var comando = AnalisadorProtocolo.Analisar("LISTAR|joao");
            Assert.AreEqual(TipoComando.Listar, comando.Tipo);
            Assert.IsNull(comando.Destinatario);
        }

        [TestMethod]
        public void SairValido_InterpretaCampos()
        {
            var comando = AnalisadorProtocolo.Analisar("SAIR|joao");
            Assert.AreEqual(TipoComando.Sair, comando.Tipo);
            Assert.AreEqual("joao", comando.Apelido);
        }

        [TestMethod]
        public void EnviarArquivoValido_InterpretaAnexo()
        {
            var comando = AnalisadorProtocolo.Analisar(
                "ENVIARARQUIVO|joao|maria|" + Data() +
                "|Veja o anexo|foto.png|AQID");
            Assert.AreEqual(TipoComando.EnviarArquivo, comando.Tipo);
            Assert.AreEqual("foto.png", comando.NomeArquivo);
            CollectionAssert.AreEqual(
                new byte[] { 1, 2, 3 }, comando.DadosArquivo);
        }

        [TestMethod]
        public void EnviarArquivoComBase64Invalido_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar(
                    "ENVIARARQUIVO|joao|maria|" + Data() +
                    "|Veja o anexo|foto.png|NAO_E_BASE64"));
        }


        [TestMethod]
        public void EnviarComRemetenteVazio_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar(
                    "ENVIAR||maria|" + Data() + "|Oi"));
        }

        [TestMethod]
        public void EnviarComBarraNaoEscapada_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar(
                    "ENVIAR|joao|maria|" + Data() + "|Oi | dia"));
        }

        [TestMethod]
        public void LinhaComQuebraNaoEscapada_LancaErro()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar(
                    "ENVIAR|joao|maria|" + Data() + "|Oi\nOutra linha"));
        }

        [TestMethod]
        public void Enviar_PreservaEspacosDoConteudo()
        {
            var comando = AnalisadorProtocolo.Analisar(
                "  enviar  |joao|maria|" + Data() + "|  Bom dia  ");
            Assert.AreEqual("  Bom dia  ", comando.Texto);
        }

        [TestMethod]
        public void EncaminharValido_InterpretaId()
        {
            var comando = AnalisadorProtocolo.Analisar(
                "ENCAMINHAR|joao|maria|abc123");
            Assert.AreEqual(TipoComando.Encaminhar, comando.Tipo);
            Assert.AreEqual("abc123", comando.IdMensagem);
        }
    }
}
