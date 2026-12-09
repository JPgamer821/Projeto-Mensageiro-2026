using ComunicacaoCompartilhada;
using System;
using System.IO;
using System.Text;

namespace ClienteMensageiro
{
    internal class CanalArquivoCliente : ICanalDeComunicacao
    {
        private readonly CanalArquivoBase entrada;
        private readonly CanalArquivoBase saida;
        private readonly string sessao = Guid.NewGuid().ToString("N");

        public CanalArquivoCliente(string pasta)
        {
            entrada = new CanalArquivoBase(Path.Combine(pasta, "entrada.txt"));
            saida = new CanalArquivoBase(Path.Combine(pasta, "saida_" + sessao + ".txt"));
        }

        public void Enviar(string mensagem)
        {
            entrada.Enviar("SESSAO|" + sessao + "|" + mensagem);
        }

        public string Receber()
        {
            string resposta = saida.Receber();
            return resposta == null ? null :
                Encoding.UTF8.GetString(Convert.FromBase64String(resposta));
        }
    }
}
