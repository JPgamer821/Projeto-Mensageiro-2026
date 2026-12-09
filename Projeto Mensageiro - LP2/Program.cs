using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using ComunicacaoCompartilhada;
using Projeto_Mensageiro___LP2.Classes;
using Projeto_Mensageiro___LP2.Servidor;
using Projeto_Mensageiro___LP2.Comunicacao;

namespace Projeto_Mensageiro___LP2
{
    internal class Program
    {
        static void Main(string[] args)
        {
            if (args.Length > 0 && args[0] == "--relatorios")
            {
                try
                {
                    MostrarRelatorios(new RepositorioEmArquivo("historico.txt").Listar(),
                        args.Length > 1 ? args[1] : "prova");
                }
                catch (Exception erro)
                {
                    Console.WriteLine("Erro ao consultar histórico: " + erro.Message);
                }
                return;
            }

            string pasta = ConfiguracaoCanal.PastaCompartilhada;
            Directory.CreateDirectory(pasta);
            var gerenciador = new GerenciadorDeUsuarios(Path.Combine(pasta, "usuarios.txt"));
            var repositorio = new RepositorioEmArquivo("historico.txt");
            var historico = new ServicoDeHistorico(repositorio);
            var servidor = new ServidorMensageiro(gerenciador, historico, pasta);
            var gerenciadorTcp = new GerenciadorConexoesTcp(servidor, 5000);
            var sessoes = new Dictionary<string, string>();
            var entrada = new CanalArquivo(Path.Combine(pasta, "entrada.txt"));

            try { gerenciadorTcp.Iniciar(); }
            catch (System.Net.Sockets.SocketException erro)
            {
                Console.WriteLine("TCP indisponível: " + erro.Message);
            }

            Console.WriteLine("=== SERVIDOR MENSAGEIRO ===");
            Console.WriteLine("Pasta compartilhada: " + pasta);
            try
            {
                Console.WriteLine("Mensagens enviadas por usuário:");
                foreach (var item in RelatoriosLinq.MensagensPorRemetente(historico.Listar()))
                    Console.WriteLine(item.Apelido + ": " + item.Total);
            }
            catch (Exception erro)
            {
                Console.WriteLine("Erro ao gerar relatório: " + erro.Message);
            }
            Console.WriteLine("Aguardando comandos...");

            try
            {
                while (true)
                {
                    try
                    {
                        string linha = entrada.Receber();
                        if (linha == null)
                        {
                            Thread.Sleep(200);
                            continue;
                        }

                        if (linha.Equals("FIM", StringComparison.OrdinalIgnoreCase)) break;

                        string sessao = null;
                        string comando = linha;
                        if (linha.StartsWith("SESSAO|"))
                        {
                            string[] partes = linha.Split(new[] { '|' }, 3);
                            Guid id;
                            if (partes.Length != 3 || !Guid.TryParseExact(partes[1], "N", out id))
                                continue;
                            sessao = id.ToString("N");
                            comando = partes[2];
                        }

                        string[] campos = comando.Split('|');
                        string apelido = campos.Length > 1 ? campos[1] : "";
                        string resposta;

                        if (sessao != null)
                        {
                            string usuario;
                            bool cadastrada = sessoes.TryGetValue(sessao, out usuario);
                            bool login = campos[0].Equals("LOGIN", StringComparison.OrdinalIgnoreCase);
                            if ((login && cadastrada) || (!login && (!cadastrada ||
                                !string.Equals(usuario, apelido, StringComparison.OrdinalIgnoreCase))))
                                resposta = "ERRO|SESSAO_INVALIDA";
                            else
                            {
                                resposta = servidor.Processar(comando);
                                if (resposta.StartsWith("OK|LOGIN|"))
                                    sessoes[sessao] = resposta.Substring("OK|LOGIN|".Length);
                                else if (resposta.StartsWith("OK|SAIR|"))
                                    sessoes.Remove(sessao);
                            }

                            string codificada = Convert.ToBase64String(Encoding.UTF8.GetBytes(resposta));
                            new CanalArquivo(Path.Combine(pasta, "saida_" + sessao + ".txt"))
                                .Enviar(codificada);
                        }
                        else
                        {
                            // Mantém o protocolo textual para testes manuais pela pasta.
                            resposta = servidor.Processar(comando);
                            if (!string.IsNullOrWhiteSpace(apelido) &&
                                apelido.IndexOfAny(Path.GetInvalidFileNameChars()) < 0)
                            {
                                new CanalArquivo(Path.Combine(pasta, "saida_" + apelido + ".txt"))
                                    .Enviar(resposta.Replace("\r\n", "\\n").Replace("\n", "\\n"));
                            }
                        }

                        Console.WriteLine(campos[0] + ": " + resposta.Split('|')[0]);
                    }
                    catch (IOException erro) { Console.WriteLine("Erro de arquivo: " + erro.Message); }
                    catch (UnauthorizedAccessException erro) { Console.WriteLine("Acesso negado: " + erro.Message); }
                }
            }
            finally
            {
                gerenciadorTcp.Encerrar();
            }
        }
        private static void MostrarRelatorios(List<Mensagem> mensagens, string termo)
        {
            Console.WriteLine("Mensagens enviadas por usuário:");
            foreach (var item in RelatoriosLinq.MensagensPorRemetente(mensagens))
                Console.WriteLine(item.Apelido + ": " + item.Total);

            Console.WriteLine("\nMensagens que contêm " + termo + ":");
            foreach (Mensagem mensagem in RelatoriosLinq.BuscarPorConteudo(mensagens, termo))
                Console.WriteLine(mensagem);

            Console.WriteLine("\nHistórico em ordem de data:");
            foreach (Mensagem mensagem in RelatoriosLinq.HistoricoOrdenado(mensagens))
                Console.WriteLine(mensagem.DataHora.ToString("dd/MM/yyyy") + " " + mensagem);
        }
    }
}
