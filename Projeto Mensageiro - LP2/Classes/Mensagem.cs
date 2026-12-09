
using System;

namespace Projeto_Mensageiro___LP2.Classes
{
    public abstract class Mensagem
    {
        public string Id { get; private set; }
        public Usuario Remetente { get; private set; }
        public Usuario Destinatario { get; private set; }
        public DateTime DataHora { get; private set; }
        public string Conteudo { get; private set; }

        protected Mensagem(Usuario remetente, Usuario destinatario, string conteudo)
            : this(remetente, destinatario, conteudo, DateTime.Now, null, false)
        {
        }

        protected Mensagem(Usuario remetente, Usuario destinatario, string conteudo, DateTime dataHora)
            : this(remetente, destinatario, conteudo, dataHora, null, false)
        {
        }

        protected Mensagem(Usuario remetente, Usuario destinatario, string conteudo, DateTime dataHora, string id)
            : this(remetente, destinatario, conteudo, dataHora, id, false)
        {
        }

        protected Mensagem(string aviso, Usuario destinatario, DateTime dataHora)
            : this(null, destinatario, aviso, dataHora, null, true)
        {
        }

        protected Mensagem(string aviso, Usuario destinatario = null)
            : this(null, destinatario, aviso, DateTime.Now, null, true)
        {
        }

        private Mensagem(
            Usuario remetente,
            Usuario destinatario,
            string conteudo,
            DateTime dataHora,
            string id,
            bool avisoSistema)
        {
            if (!avisoSistema && remetente == null)
                throw new ArgumentNullException(nameof(remetente));

            if (!avisoSistema && destinatario == null)
                throw new ArgumentNullException(nameof(destinatario));

            if (string.IsNullOrWhiteSpace(conteudo))
                throw new ArgumentException("A mensagem nao pode estar vazia.", nameof(conteudo));

            if (dataHora == DateTime.MinValue)
                throw new ArgumentException("Informe uma data valida.", nameof(dataHora));

            Id = string.IsNullOrWhiteSpace(id)
                ? Guid.NewGuid().ToString("N")
                : id;

            Remetente = remetente;
            Destinatario = destinatario;
            Conteudo = conteudo;
            DataHora = dataHora;
        }

        public override string ToString()
        {
            string autor = Remetente == null ? "SISTEMA" : Remetente.Apelido;

            return $"{DataHora:HH:mm} - {autor}: {Conteudo} [MSGID:{Id}]";
        }
    }
}
