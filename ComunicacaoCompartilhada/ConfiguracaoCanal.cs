using System;
using System.IO;

namespace ComunicacaoCompartilhada
{
    public static class ConfiguracaoCanal
    {
        public static string PastaCompartilhada
        {
            get
            {
                string pasta = Environment.GetEnvironmentVariable("MENSAGEIRO_PASTA");
                return string.IsNullOrWhiteSpace(pasta)
                    ? Path.Combine(Environment.GetFolderPath(
                        Environment.SpecialFolder.LocalApplicationData), "MensageiroCompartilhado")
                    : Path.GetFullPath(pasta);
            }
        }

        public static string EnderecoServidor
        {
            get
            {
                string ip = Environment.GetEnvironmentVariable("MENSAGEIRO_IP");
                return string.IsNullOrWhiteSpace(ip) ? "127.0.0.1" : ip;
            }
        }
    }
}
