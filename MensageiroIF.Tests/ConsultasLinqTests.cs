using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Projeto_Mensageiro___LP2.Classes;

namespace MensageiroIF.Tests
{
    [TestClass]
    public class ConsultasLinqTests
    {
        private static readonly DateTime DataBase =
            new DateTime(2026, 11, 4, 9, 0, 0, DateTimeKind.Utc);

        private static List<Mensagem> CriarExemplos()
        {
            var joao = new Usuario("joao");
            var maria = new Usuario("maria");
            var ana = new Usuario("ana");

            return new List<Mensagem>
            {
                new MensagemTexto(joao, maria, "Primeira", DataBase.AddMinutes(1)),
                new MensagemTexto(maria, joao, "Segunda", DataBase.AddMinutes(2)),
                new MensagemArquivo(joao, ana, "Anexo", "foto.png", DataBase.AddMinutes(3)),
                new MensagemSistema(joao, TipoAvisoSistema.Entrada, DataBase)
            };
        }

        [TestMethod]
        public void MensagensPorRemetente_ContaEnviosESemAvisos()
        {
            var relatorio = RelatoriosLinq.MensagensPorRemetente(CriarExemplos());
            Assert.AreEqual(2, relatorio.Count);
            Assert.AreEqual("joao", relatorio[0].Apelido);
            Assert.AreEqual(2, relatorio[0].Total);
            Assert.AreEqual("maria", relatorio[1].Apelido);
            Assert.AreEqual(1, relatorio[1].Total);
        }

        [TestMethod]
        public void MensagensPorTipo_ContaTextoArquivoESistema()
        {
            var relatorio = RelatoriosLinq.MensagensPorTipo(CriarExemplos());
            Assert.AreEqual(2, relatorio.Single(item => item.Tipo == "Texto").Total);
            Assert.AreEqual(1, relatorio.Single(item => item.Tipo == "Arquivo").Total);
            Assert.AreEqual(1, relatorio.Single(item => item.Tipo == "Sistema").Total);
        }

        [TestMethod]
        public void HistoricoEntre_FiltraEOrdenaCronologicamente()
        {
            var mensagens = CriarExemplos();
            var resultado = RelatoriosLinq.HistoricoEntre(
                mensagens.AsEnumerable().Reverse(), "JOAO", "maria");

            Assert.AreEqual(2, resultado.Count);
            Assert.AreEqual("Primeira", resultado[0].Conteudo);
            Assert.AreEqual("Segunda", resultado[1].Conteudo);
        }

        [TestMethod]
        public void BuscarPorConteudo_IgnoraMaiusculas()
        {
            var resultado = RelatoriosLinq.BuscarPorConteudo(CriarExemplos(), "PRIMEIRA");
            Assert.AreEqual(1, resultado.Count);
            Assert.AreEqual("Primeira", resultado[0].Conteudo);
        }

        [TestMethod]
        public void HistoricoOrdenado_ColocaTodosOsTiposEmOrdem()
        {
            var resultado = RelatoriosLinq.HistoricoOrdenado(CriarExemplos().AsEnumerable().Reverse());
            Assert.AreEqual(4, resultado.Count);
            Assert.IsInstanceOfType(resultado[0], typeof(MensagemSistema));
            Assert.AreEqual("Anexo", resultado[3].Conteudo);
        }

        [TestMethod]
        public void ListaVazia_RetornaRelatorioVazio()
        {
            Assert.AreEqual(0,
                RelatoriosLinq.MensagensPorRemetente(new Mensagem[0]).Count);
            Assert.AreEqual(0,
                RelatoriosLinq.MensagensPorTipo(new Mensagem[0]).Count);
        }

        [TestMethod]
        public void ColecaoNula_LancaExcecao()
        {
            Assert.ThrowsException<ArgumentNullException>(
                () => RelatoriosLinq.MensagensPorTipo(null));
        }
    }
}
