using System;
using System.Globalization;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Projeto_Mensageiro___LP2.Comunicacao;

namespace MensageiroIF.Tests
{
    [TestClass]
    public class AnalisadorProtocoloTests
    {
        private static string DataFixa()
        {
            return new DateTime(2026, 10, 14, 9, 12, 0, DateTimeKind.Utc)
                .ToString("o", CultureInfo.InvariantCulture);
        }

        [TestMethod]
        public void LoginValido_InterpretaApelido()
        {
            var comando = AnalisadorProtocolo.Analisar("LOGIN|ana");
            Assert.AreEqual(TipoComando.Login, comando.Tipo);
            Assert.AreEqual("ana", comando.Apelido);
        }

        [TestMethod]
        public void LoginSemApelido_Recusa()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar("LOGIN|"));
        }

        [TestMethod]
        public void LinhaVazia_Recusa()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar("   "));
        }

        [TestMethod]
        public void ComandoDesconhecido_Recusa()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar("INVENTADO|ana"));
        }

        [TestMethod]
        public void EnviarValido_InterpretaCampos()
        {
            var comando = AnalisadorProtocolo.Analisar(
                "ENVIAR|ana|bruno|" + DataFixa() + "|Bom dia");
            Assert.AreEqual(TipoComando.Enviar, comando.Tipo);
            Assert.AreEqual("ana", comando.Remetente);
            Assert.AreEqual("bruno", comando.Destinatario);
            Assert.AreEqual("Bom dia", comando.Texto);
            Assert.IsTrue(comando.DataHora.HasValue);
        }

        [TestMethod]
        public void EnviarIncompleto_Recusa()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar("ENVIAR|ana|bruno"));
        }

        [TestMethod]
        public void EnviarComDataInvalida_Recusa()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.Analisar("ENVIAR|ana|bruno|ontem|Oi"));
        }

        [TestMethod]
        public void TextoComSeparador_RecuperaConteudoOriginal()
        {
            string original = "Oi | tudo 100% bem?\nSim";
            string codificado = AnalisadorProtocolo.CodificarTexto(original);
            var comando = AnalisadorProtocolo.Analisar(
                "ENVIAR|ana|bruno|" + DataFixa() + "|" + codificado);
            Assert.AreEqual(original, comando.Texto);
        }

        [TestMethod]
        public void EscapeDesconhecido_Recusa()
        {
            Assert.ThrowsException<ProtocoloInvalidoException>(
                () => AnalisadorProtocolo.DecodificarTexto("Oi%ZZ"));
        }

        [TestMethod]
        public void ListarComContato_InterpretaCampos()
        {
            var comando = AnalisadorProtocolo.Analisar("LISTAR|ana|bruno");
            Assert.AreEqual(TipoComando.Listar, comando.Tipo);
            Assert.AreEqual("ana", comando.Apelido);
            Assert.AreEqual("bruno", comando.Destinatario);
        }

        [TestMethod]
        public void SairValido_InterpretaApelido()
        {
            var comando = AnalisadorProtocolo.Analisar("SAIR|ana");
            Assert.AreEqual(TipoComando.Sair, comando.Tipo);
            Assert.AreEqual("ana", comando.Apelido);
        }
    }
}
