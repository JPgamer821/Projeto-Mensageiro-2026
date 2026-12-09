using System;
using System.Collections.Generic;
using System.Linq;

namespace Projeto_Mensageiro___LP2.Classes
{
    /// <summary>
    /// Consultas LINQ sobre mensagens, independentes da interface e do servidor.
    /// </summary>
    public static class RelatoriosLinq
    {
        public sealed class TotalPorRemetente
        {
            public string Apelido { get; private set; }
            public int Total { get; private set; }

            public TotalPorRemetente(string apelido, int total)
            {
                Apelido = apelido;
                Total = total;
            }
        }

        public sealed class TotalPorTipo
        {
            public string Tipo { get; private set; }
            public int Total { get; private set; }

            public TotalPorTipo(string tipo, int total)
            {
                Tipo = tipo;
                Total = total;
            }
        }

        /// <summary>Conta as mensagens enviadas por cada usuario, exceto avisos do sistema.</summary>
        public static IReadOnlyList<TotalPorRemetente> MensagensPorRemetente(
            IEnumerable<Mensagem> mensagens)
        {
            if (mensagens == null)
                throw new ArgumentNullException(nameof(mensagens));

            return mensagens
                .Where(m => m != null && !(m is MensagemSistema) && m.Remetente != null)
                .GroupBy(m => m.Remetente.Apelido, StringComparer.OrdinalIgnoreCase)
                .Select(grupo => new TotalPorRemetente(grupo.Key, grupo.Count()))
                .OrderByDescending(item => item.Total)
                .ThenBy(item => item.Apelido, StringComparer.OrdinalIgnoreCase)
                .ToList()
                .AsReadOnly();
        }

        /// <summary>Agrupa mensagens em Texto, Arquivo, Sistema ou Outro.</summary>
        public static IReadOnlyList<TotalPorTipo> MensagensPorTipo(
            IEnumerable<Mensagem> mensagens)
        {
            if (mensagens == null)
                throw new ArgumentNullException(nameof(mensagens));

            return mensagens
                .Where(m => m != null)
                .GroupBy(m => m is MensagemAudio ? "Audio" :
                    m is MensagemArquivo ? "Arquivo" :
                    m is MensagemSistema ? "Sistema" :
                    m is MensagemTexto ? "Texto" : "Outro")
                .Select(grupo => new TotalPorTipo(grupo.Key, grupo.Count()))
                .OrderBy(item => item.Tipo, StringComparer.OrdinalIgnoreCase)
                .ToList()
                .AsReadOnly();
        }

        public static IReadOnlyList<Mensagem> BuscarPorConteudo(
            IEnumerable<Mensagem> mensagens, string termo)
        {
            if (mensagens == null) throw new ArgumentNullException(nameof(mensagens));
            if (string.IsNullOrWhiteSpace(termo))
                throw new ArgumentException("Informe o termo da busca.");

            return mensagens.Where(m => m != null &&
                m.Conteudo.IndexOf(termo, StringComparison.OrdinalIgnoreCase) >= 0)
                .OrderBy(m => m.DataHora).ToList().AsReadOnly();
        }

        public static IReadOnlyList<Mensagem> HistoricoOrdenado(IEnumerable<Mensagem> mensagens)
        {
            if (mensagens == null) throw new ArgumentNullException(nameof(mensagens));

            return mensagens.Where(m => m != null)
                .OrderBy(m => m.DataHora).ToList().AsReadOnly();
        }

        /// <summary>Seleciona mensagens trocadas entre dois usuarios, em ordem cronologica.</summary>
        public static IReadOnlyList<Mensagem> HistoricoEntre(
            IEnumerable<Mensagem> mensagens, string apelido1, string apelido2)
        {
            if (mensagens == null)
                throw new ArgumentNullException(nameof(mensagens));
            if (string.IsNullOrWhiteSpace(apelido1))
                throw new ArgumentException("Informe o primeiro apelido.", nameof(apelido1));
            if (string.IsNullOrWhiteSpace(apelido2))
                throw new ArgumentException("Informe o segundo apelido.", nameof(apelido2));

            return mensagens
                .Where(m => m != null && !(m is MensagemSistema) &&
                    m.Remetente != null && m.Destinatario != null &&
                    ((string.Equals(m.Remetente.Apelido, apelido1,
                         StringComparison.OrdinalIgnoreCase) &&
                      string.Equals(m.Destinatario.Apelido, apelido2,
                         StringComparison.OrdinalIgnoreCase)) ||
                     (string.Equals(m.Remetente.Apelido, apelido2,
                         StringComparison.OrdinalIgnoreCase) &&
                      string.Equals(m.Destinatario.Apelido, apelido1,
                         StringComparison.OrdinalIgnoreCase))))
                .OrderBy(m => m.DataHora)
                .ToList()
                .AsReadOnly();
        }
    }
}
