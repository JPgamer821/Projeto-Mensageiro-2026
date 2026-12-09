using System;

namespace Projeto_Mensageiro___LP2.Classes
{
    public class MensagemAudio : MensagemArquivo
    {
        public int DuracaoSegundos { get; private set; }

        public MensagemAudio(Usuario remetente, Usuario destinatario, string arquivo,
            int duracao, DateTime data, string id = null)
            : base(remetente, destinatario, "Mensagem de voz", "audio.wav", arquivo, data, id)
        {
            if (duracao < 1 || duracao > 30)
                throw new ArgumentOutOfRangeException(nameof(duracao));
            DuracaoSegundos = duracao;
        }

        public override string ToString()
        {
            return DataHora.ToString("HH:mm") + " - " + Remetente.Apelido +
                ": Mensagem de voz [AUDIO:" + DuracaoSegundos + "] [MSGID:" + Id + "]";
        }
    }
}
