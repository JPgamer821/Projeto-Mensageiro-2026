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
        private static readonly DateTime Base =
            new DateTime(2026, 10, 14, 9, 0, 0, DateTimeKind.Utc);

        private static List<Mensagem> Exemplo()
        {
            var ana = new Usuario("ana");
            var bruno = new Usuario("bruno");
            var carla = new Usuario("carla");
            return new List<Mensagem>
            {
                new MensagemTexto(ana, bruno, "Primeira", Base.AddMinutes(1)),
                new MensagemTexto(bruno, ana, "Segunda", Base.AddMinutes(2)),
                new MensagemArquivo(ana, carla, "Anexo", "foto.png", Base.AddMinutes(3)),
                new MensagemSistema(ana, TipoAvisoSistema.Entrada, Base)
            };
        }

        [TestMethod]
        public void RelatorioPorRemetente_ContaSomenteEnvios()
        {
            var relatorio = RelatoriosLinq.ContarPorRemetente(Exemplo());
            Assert.AreEqual(2, relatorio.Count);
            Assert.AreEqual("ana", relatorio[0].Apelido);
            Assert.AreEqual(2, relatorio[0].Quantidade);
            Assert.AreEqual("bruno", relatorio[1].Apelido);
            Assert.AreEqual(1, relatorio[1].Quantidade);
        }

        [TestMethod]
        public void RelatorioPorTipo_ContaTextoArquivoESistema()
        {
            var relatorio = RelatoriosLinq.ContarPorTipo(Exemplo());
            Assert.AreEqual(2, relatorio.Single(r => r.Tipo == "Texto").Quantidade);
            Assert.AreEqual(1, relatorio.Single(r => r.Tipo == "Arquivo").Quantidade);
            Assert.AreEqual(1, relatorio.Single(r => r.Tipo == "Sistema").Quantidade);
        }

        [TestMethod]
        public void HistoricoEntre_FiltraConversaEOrdena()
        {
            var mensagens = Exemplo();
            var filtradas = RelatoriosLinq.HistoricoEntre(
                mensagens.AsEnumerable().Reverse(), "ANA", "bruno");
            Assert.AreEqual(2, filtradas.Count);
            Assert.AreEqual("Primeira", filtradas[0].Conteudo);
            Assert.AreEqual("Segunda", filtradas[1].Conteudo);
        }
    }
}
