using System;
using System.Text;

namespace ComunicacaoCompartilhada
{
    public static class FormatoAudio
    {
        public static bool TentarDuracao(byte[] dados, out int segundos)
        {
            segundos = 0;
            if (dados == null || dados.Length < 44 || dados.Length > 5 * 1024 * 1024 ||
                Encoding.ASCII.GetString(dados, 0, 4) != "RIFF" ||
                Encoding.ASCII.GetString(dados, 8, 4) != "WAVE")
                return false;
            if (BitConverter.ToUInt32(dados, 4) != dados.Length - 8) return false;

            int taxa = 0;
            int alinhamento = 0;
            int tamanhoAudio = 0;
            for (int pos = 12; pos <= dados.Length - 8;)
            {
                string bloco = Encoding.ASCII.GetString(dados, pos, 4);
                uint tamanho = BitConverter.ToUInt32(dados, pos + 4);
                int inicio = pos + 8;
                if (tamanho > dados.Length - inicio) return false;

                if (bloco == "fmt ")
                {
                    if (tamanho < 16 || taxa != 0 || BitConverter.ToUInt16(dados, inicio) != 1)
                        return false;
                    int canais = BitConverter.ToUInt16(dados, inicio + 2);
                    uint frequencia = BitConverter.ToUInt32(dados, inicio + 4);
                    uint bytesPorSegundo = BitConverter.ToUInt32(dados, inicio + 8);
                    alinhamento = BitConverter.ToUInt16(dados, inicio + 12);
                    int bits = BitConverter.ToUInt16(dados, inicio + 14);
                    if (canais < 1 || canais > 2 || frequencia < 8000 || frequencia > 48000 ||
                        (bits != 8 && bits != 16) || alinhamento != canais * bits / 8 ||
                        bytesPorSegundo != frequencia * alinhamento)
                        return false;
                    taxa = (int)bytesPorSegundo;
                }
                else if (bloco == "data")
                {
                    if (tamanhoAudio != 0 || tamanho == 0) return false;
                    tamanhoAudio = (int)tamanho;
                }

                long proximo = (long)inicio + tamanho + (tamanho % 2);
                if (proximo > dados.Length) return false;
                pos = (int)proximo;
            }
            if (taxa == 0 || tamanhoAudio == 0 || tamanhoAudio % alinhamento != 0 ||
                tamanhoAudio > 30 * taxa) return false;
            segundos = (int)Math.Ceiling((double)tamanhoAudio / taxa);
            return true;
        }
    }
}
