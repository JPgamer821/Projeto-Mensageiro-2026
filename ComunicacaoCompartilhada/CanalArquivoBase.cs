using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;

namespace ComunicacaoCompartilhada
{
    public class CanalArquivoBase : ICanalDeComunicacao
    {
        private readonly string caminho;

        public CanalArquivoBase(string caminho)
        {
            this.caminho = Path.GetFullPath(caminho);
            Directory.CreateDirectory(Path.GetDirectoryName(this.caminho));
        }

        private FileStream Abrir()
        {
            // O bloqueio do arquivo funciona também quando a pasta está na rede.
            for (int i = 0; ; i++)
            {
                try
                {
                    return new FileStream(caminho, FileMode.OpenOrCreate,
                        FileAccess.ReadWrite, FileShare.None);
                }
                catch (IOException)
                {
                    if (i >= 39) throw;
                    Thread.Sleep(25);
                }
            }
        }

        public void Enviar(string mensagem)
        {
            using (FileStream arquivo = Abrir())
            {
                arquivo.Seek(0, SeekOrigin.End);
                using (StreamWriter escritor = new StreamWriter(arquivo, new UTF8Encoding(false)))
                    escritor.WriteLine(mensagem);
            }
        }

        public string Receber()
        {
            using (FileStream arquivo = Abrir())
            {
                string texto;
                using (StreamReader leitor = new StreamReader(arquivo, Encoding.UTF8,
                    true, 1024, true))
                    texto = leitor.ReadToEnd();

                if (texto.Length == 0) return null;
                string[] linhas = texto.Replace("\r\n", "\n").Split('\n');
                string mensagem = linhas[0];

                arquivo.Position = 0;
                arquivo.SetLength(0);
                using (StreamWriter escritor = new StreamWriter(arquivo, new UTF8Encoding(false)))
                    escritor.Write(string.Join("\n", linhas.Skip(1)));

                return mensagem;
            }
        }
    }
}
