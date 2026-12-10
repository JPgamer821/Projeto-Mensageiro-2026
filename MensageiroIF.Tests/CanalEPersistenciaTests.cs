using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using ComunicacaoCompartilhada;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Projeto_Mensageiro___LP2.Classes;

namespace MensageiroIF.Tests
{
    [TestClass]
    public class CanalEPersistenciaTests
    {
        private string pasta;

        [TestInitialize]
        public void Preparar()
        {
            pasta = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(pasta);
        }

        [TestCleanup]
        public void Limpar()
        {
            Directory.Delete(pasta, true);
        }

        [TestMethod]
        public void CanalArquivo_EntregaEmOrdem()
        {
            string caminho = Path.Combine(pasta, "entrada.txt");
            ICanalDeComunicacao escritor = new CanalArquivoBase(caminho);
            ICanalDeComunicacao leitor = new CanalArquivoBase(caminho);

            Assert.IsNull(leitor.Receber());
            escritor.Enviar("LOGIN|joao");
            escritor.Enviar("LISTAR|joao");
            Assert.AreEqual("LOGIN|joao", leitor.Receber());
            Assert.AreEqual("LISTAR|joao", leitor.Receber());
            Assert.IsNull(leitor.Receber());
        }

        [TestMethod]
        public void CanalTcp_EnviaERecebePelaInterface()
        {
            TcpListener listener = new TcpListener(IPAddress.Loopback, 0);
            listener.Start();

            try
            {
                int porta = ((IPEndPoint)listener.LocalEndpoint).Port;
                using (var cliente = new CanalTcpCliente("127.0.0.1", porta))
                using (var servidor = new ConexaoTcp(listener.AcceptTcpClient()))
                {
                    ICanalDeComunicacao origem = cliente;
                    ICanalDeComunicacao destino = servidor;

                    origem.Enviar("LOGIN|joao");
                    Assert.AreEqual("LOGIN|joao", Aguardar(destino));
                    destino.Enviar("OK|LOGIN|joao");
                    Assert.AreEqual("OK|LOGIN|joao", Aguardar(origem));
                }
            }
            finally { listener.Stop(); }
        }

        private string Aguardar(ICanalDeComunicacao canal)
        {
            for (int i = 0; i < 200; i++)
            {
                string resposta = canal.Receber();
                if (resposta != null) return resposta;
                Thread.Sleep(10);
            }
            Assert.Fail("O canal não entregou a mensagem.");
            return null;
        }

        [TestMethod]
        public void Repositorio_ReabreHistoricoComOsTresTipos()
        {
            string caminho = Path.Combine(pasta, "historico.txt");
            var joao = new Usuario("joao");
            var maria = new Usuario("maria");
            var repositorio = new RepositorioEmArquivo(caminho);

            repositorio.Guardar(new MensagemTexto(joao, maria, "Oi | 100%"));
            repositorio.Guardar(new MensagemArquivo(maria, joao, "Anexo", "foto.png"));
            repositorio.Guardar(new MensagemSistema(maria, TipoAvisoSistema.Saida));

            var mensagens = new RepositorioEmArquivo(caminho).Listar();

            Assert.AreEqual(3, mensagens.Count);
            Assert.AreEqual("Oi | 100%", mensagens.OfType<MensagemTexto>().Single().Conteudo);
            Assert.AreEqual("foto.png", mensagens.OfType<MensagemArquivo>().Single().NomeArquivo);
            Assert.AreEqual(TipoAvisoSistema.Saida, mensagens.OfType<MensagemSistema>().Single().Tipo);
        }


        [TestMethod]
        public void Repositorio_HistoricoNovoAppendReaberturaELinhaVazia()
        {
            string caminho = Path.Combine(pasta, "historico.txt");
            Assert.IsFalse(File.Exists(caminho));
            var joao = new Usuario("joao");
            var maria = new Usuario("maria");
            var repositorio = new RepositorioEmArquivo(caminho);
            Assert.AreEqual(0, repositorio.Listar().Count);

            repositorio.Guardar(new MensagemTexto(joao, maria, "Primeira"));
            repositorio.Guardar(new MensagemTexto(maria, joao, "Segunda"));
            repositorio.Guardar(new MensagemTexto(joao, maria, "Terceira | 100%"));
            Assert.AreEqual(3, File.ReadAllLines(caminho).Length);

            repositorio = new RepositorioEmArquivo(caminho);
            Assert.AreEqual(3, repositorio.Listar().Count);
            Assert.AreEqual("Terceira | 100%", repositorio.Listar()[2].Conteudo);
            repositorio.Guardar(new MensagemTexto(maria, joao, "Quarta"));
            Assert.AreEqual(4, File.ReadAllLines(caminho).Length);

            File.AppendAllText(caminho, Environment.NewLine);
            var mensagens = new RepositorioEmArquivo(caminho).Listar();
            Assert.AreEqual(4, mensagens.Count);
            CollectionAssert.AreEqual(new[] { "Primeira", "Segunda", "Terceira | 100%", "Quarta" },
                mensagens.Select(m => m.Conteudo).ToArray());
        }

        [TestMethod]
        public void Repositorio_LiberaArquivoAposGravarELer()
        {
            string caminho = Path.Combine(pasta, "historico.txt");
            var repositorio = new RepositorioEmArquivo(caminho);
            repositorio.Guardar(new MensagemTexto(new Usuario("joao"), new Usuario("maria"), "Oi"));
            Assert.AreEqual(1, repositorio.Listar().Count);
            using (var arquivo = File.Open(caminho, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Assert.IsTrue(arquivo.Length > 0);
            File.Delete(caminho);
            Assert.IsFalse(File.Exists(caminho));
            Assert.AreEqual(0, new RepositorioEmArquivo(caminho).Listar().Count);
        }

        [TestMethod]
        public void Usuario_MesmoApelidoNaoDuplicaNoHashSet()
        {
            var usuarios = new HashSet<Usuario>();
            usuarios.Add(new Usuario("joao"));
            usuarios.Add(new Usuario("JOAO"));
            Assert.AreEqual(1, usuarios.Count);
        }
    }
}
