using System;
using System.Collections.Generic;
using System.Linq;

namespace Projeto_Mensageiro___LP2.Classes
{
    // Consultas LINQ separadas da interface gráfica para facilitar testes e reuso.
    public static class RelatoriosLinq
    {
        public sealed class QuantidadePorRemetente
        {
            public string Apelido { get; private set; }
            public int Quantidade { get; private set; }

            public QuantidadePorRemetente(string apelido, int quantidade)
            {
                Apelido = apelido;
                Quantidade = quantidade;
            }
        }

        public sealed class QuantidadePorTipo
        {
            public string Tipo { get; private set; }
            public int Quantidade { get; private set; }

            public QuantidadePorTipo(string tipo, int quantidade)
            {
                Tipo = tipo;
                Quantidade = quantidade;
            }
        }

        // GroupBy + Count + OrderByDescending: quantidade de envios por usuário.
        public static IReadOnlyList<QuantidadePorRemetente> ContarPorRemetente(
            IEnumerable<Mensagem> mensagens)
        {
            if (mensagens == null)
                throw new ArgumentNullException(nameof(mensagens));

            return mensagens
                .Where(m => m != null && !(m is MensagemSistema) && m.Remetente != null)
                .GroupBy(m => m.Remetente.Apelido, StringComparer.OrdinalIgnoreCase)
                .Select(grupo => new QuantidadePorRemetente(grupo.Key, grupo.Count()))
                .OrderByDescending(item => item.Quantidade)
                .ThenBy(item => item.Apelido, StringComparer.OrdinalIgnoreCase)
                .ToList()
                .AsReadOnly();
        }

        // Relatório agrupando mensagens de texto, anexos e avisos do sistema.
        public static IReadOnlyList<QuantidadePorTipo> ContarPorTipo(
            IEnumerable<Mensagem> mensagens)
        {
            if (mensagens == null)
                throw new ArgumentNullException(nameof(mensagens));

            return mensagens
                .Where(m => m != null)
                .GroupBy(m => m is MensagemArquivo ? "Arquivo"
                    : m is MensagemSistema ? "Sistema"
                    : m is MensagemTexto ? "Texto" : "Outro")
                .Select(grupo => new QuantidadePorTipo(grupo.Key, grupo.Count()))
                .OrderBy(item => item.Tipo, StringComparer.OrdinalIgnoreCase)
                .ToList()
                .AsReadOnly();
        }

        // Where + OrderBy: somente mensagens entre dois participantes, em ordem temporal.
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
                .Where(m => m != null &&
                    !(m is MensagemSistema) &&
                    m.Remetente != null &&
                    m.Destinatario != null &&
                    ((string.Equals(m.Remetente.Apelido, apelido1, StringComparison.OrdinalIgnoreCase) &&
                      string.Equals(m.Destinatario.Apelido, apelido2, StringComparison.OrdinalIgnoreCase)) ||
                     (string.Equals(m.Remetente.Apelido, apelido2, StringComparison.OrdinalIgnoreCase) &&
                      string.Equals(m.Destinatario.Apelido, apelido1, StringComparison.OrdinalIgnoreCase))))
                .OrderBy(m => m.DataHora)
                .ToList()
                .AsReadOnly();
        }
    }
}
