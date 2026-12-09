using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace ClienteMensageiro
{
    internal sealed class GravadorAudio : IDisposable
    {
        private readonly string alias = "voz" + Guid.NewGuid().ToString("N");
        private bool aberto;

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern int mciSendString(string comando, StringBuilder retorno,
            int tamanho, IntPtr janela);

        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        private static extern bool mciGetErrorString(int codigo, StringBuilder texto, int tamanho);

        private void Executar(string comando)
        {
            int erro = mciSendString(comando, null, 0, IntPtr.Zero);
            if (erro == 0) return;
            var texto = new StringBuilder(256);
            mciGetErrorString(erro, texto, texto.Capacity);
            throw new InvalidOperationException(texto.ToString());
        }

        public void Iniciar()
        {
            Executar("open new type waveaudio alias " + alias);
            aberto = true;
            try
            {
                Executar("set " + alias + " time format milliseconds");
                Executar("set " + alias + " channels 1 samplespersec 16000 bitspersample 16 alignment 2 bytespersec 32000");
                Executar("record " + alias);
            }
            catch { Dispose(); throw; }
        }

        public byte[] Finalizar()
        {
            string arquivo = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".wav");
            try
            {
                Executar("stop " + alias);
                Executar("save " + alias + " \"" + arquivo + "\"");
                return File.ReadAllBytes(arquivo);
            }
            finally
            {
                Dispose();
                if (File.Exists(arquivo)) File.Delete(arquivo);
            }
        }

        public void Dispose()
        {
            if (!aberto) return;
            mciSendString("close " + alias, null, 0, IntPtr.Zero);
            aberto = false;
        }
    }
}
