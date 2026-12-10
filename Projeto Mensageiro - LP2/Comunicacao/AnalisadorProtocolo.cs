using System;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;

namespace Projeto_Mensageiro___LP2.Comunicacao
{
    public static class AnalisadorProtocolo
    {
        private const string FormatoData = "o";

        public static ComandoProtocolo Analisar(string linha)
        {
            if (string.IsNullOrWhiteSpace(linha))
                throw new ProtocoloInvalidoException("A linha esta vazia.");

            // Valida o envelope textual antes de dividir os campos.
            // CR, LF e barras no conteúdo são transportados pelos escapes do protocolo.
            if (!Regex.IsMatch(linha, @"\A[ \t]*[A-Za-z]+[ \t]*(?:\|[^\r\n]*)?\z"))
                throw new ProtocoloInvalidoException("Formato de linha invalido.");

            bool enviarTexto = Regex.IsMatch(linha, @"\A[ \t]*ENVIAR[ \t]*(?:\||\z)",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

            if (enviarTexto && !Regex.IsMatch(linha,
                @"\A[ \t]*ENVIAR[ \t]*\|[^|\r\n]+\|[^|\r\n]+\|\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}\.\d{7}(?:Z|[+-]\d{2}:\d{2})?\|[^|\r\n]+\z",
                RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                throw new ProtocoloInvalidoException("Formato invalido no comando ENVIAR.");

            // ENVIAR tem cinco campos. Os demais têm no máximo sete;
            // o oitavo pedaço permite detectar campos excedentes sem dividi-los indefinidamente.
            string[] campos = linha.Split(new[] { '|' }, enviarTexto ? 5 : 8);
            string comando = campos[0].Trim().ToUpperInvariant();

            switch (comando)
            {
                case "LOGIN":
                    VerificarQuantidade(campos, 2);

                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.Login,
                        Apelido = ValidarApelido(campos[1])
                    };

                case "ENVIAR":
                    VerificarQuantidade(campos, 5);

                    DateTime data;

                    if (!DateTime.TryParseExact(
                        campos[3],
                        FormatoData,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out data))
                    {
                        throw new ProtocoloInvalidoException(
                            "Data e hora invalidas.");
                    }

                    string texto = DecodificarTexto(campos[4]);

                    if (string.IsNullOrWhiteSpace(texto))
                        throw new ProtocoloInvalidoException(
                            "O texto da mensagem esta vazio.");

                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.Enviar,
                        Remetente = ValidarApelido(campos[1]),
                        Destinatario = ValidarApelido(campos[2]),
                        DataHora = data,
                        Texto = texto
                    };

                case "ENVIARARQUIVO":
                    VerificarQuantidade(campos, 7);

                    DateTime dataArquivo;

                    if (!DateTime.TryParseExact(
                        campos[3],
                        FormatoData,
                        CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind,
                        out dataArquivo))
                    {
                        throw new ProtocoloInvalidoException(
                            "Data e hora invalidas.");
                    }

                    string descricao = DecodificarTexto(campos[4]);
                    string nomeArquivo = DecodificarTexto(campos[5]);

                    if (string.IsNullOrWhiteSpace(nomeArquivo))
                        throw new ProtocoloInvalidoException(
                            "Nome do arquivo vazio.");

                    if (string.IsNullOrWhiteSpace(descricao))
                        throw new ProtocoloInvalidoException(
                            "Descricao do arquivo vazia.");

                    byte[] dadosArquivo;

                    try
                    {
                        dadosArquivo = Convert.FromBase64String(campos[6]);
                    }
                    catch (FormatException)
                    {
                        throw new ProtocoloInvalidoException(
                            "Conteudo do arquivo invalido.");
                    }

                    if (dadosArquivo.Length == 0)
                        throw new ProtocoloInvalidoException(
                            "O arquivo esta vazio.");

                    if (dadosArquivo.Length > 5 * 1024 * 1024)
                        throw new ProtocoloInvalidoException(
                            "O arquivo ultrapassa o limite de 5 MB.");

                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.EnviarArquivo,
                        Remetente = ValidarApelido(campos[1]),
                        Destinatario = ValidarApelido(campos[2]),
                        DataHora = dataArquivo,
                        Texto = descricao,
                        NomeArquivo = nomeArquivo,
                        DadosArquivo = dadosArquivo
                    };

                case "ENVIARAUDIO":
                    VerificarQuantidade(campos, 5);
                    DateTime dataAudio;
                    if (!DateTime.TryParseExact(campos[3], FormatoData, CultureInfo.InvariantCulture,
                        DateTimeStyles.RoundtripKind, out dataAudio))
                        throw new ProtocoloInvalidoException("Data e hora invalidas.");
                    if (campos[4].Length > 6990508)
                        throw new ProtocoloInvalidoException("Audio muito grande.");
                    byte[] audio;
                    try { audio = Convert.FromBase64String(campos[4]); }
                    catch (FormatException) { throw new ProtocoloInvalidoException("Audio invalido."); }
                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.EnviarAudio,
                        Remetente = ValidarApelido(campos[1]),
                        Destinatario = ValidarApelido(campos[2]),
                        DataHora = dataAudio,
                        NomeArquivo = "audio.wav",
                        DadosArquivo = audio
                    };

                case "BAIXARAUDIO":
                    VerificarQuantidade(campos, 3);
                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.BaixarAudio,
                        Apelido = ValidarApelido(campos[1]),
                        IdMensagem = ValidarIdMensagem(campos[2])
                    };

                case "LISTAR":
                    if (campos.Length != 2 && campos.Length != 3)
                    {
                        throw new ProtocoloInvalidoException(
                            "Quantidade de campos invalida no comando LISTAR.");
                    }

                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.Listar,
                        Apelido = ValidarApelido(campos[1]),
                        Destinatario = campos.Length == 3
                            ? ValidarApelido(campos[2])
                            : null
                    };

                case "USUARIOS":
                    VerificarQuantidade(campos, 2);
                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.ListarUsuarios,
                        Apelido = ValidarApelido(campos[1])
                    };

                case "ADICIONARCONTATO":
                    VerificarQuantidade(campos, 3);
                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.AdicionarContato,
                        Apelido = ValidarApelido(campos[1]),
                        Destinatario = ValidarApelido(campos[2])
                    };

                case "EXCLUIR":
                    VerificarQuantidade(campos, 3);

                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.Excluir,
                        Apelido = ValidarApelido(campos[1]),
                        IdMensagem = ValidarIdMensagem(campos[2])
                    };

                case "ENCAMINHAR":
                    VerificarQuantidade(campos, 4);

                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.Encaminhar,
                        Apelido = ValidarApelido(campos[1]),
                        Destinatario = ValidarApelido(campos[2]),
                        IdMensagem = ValidarIdMensagem(campos[3])
                    };

                case "NAOLIDAS":
                    VerificarQuantidade(campos, 2);
                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.ListarNaoLidas,
                        Apelido = ValidarApelido(campos[1])
                    };

                case "LIDA":
                    VerificarQuantidade(campos, 3);
                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.MarcarLida,
                        Apelido = ValidarApelido(campos[1]),
                        Destinatario = ValidarApelido(campos[2])
                    };

                case "PERFIL":
                    if (campos.Length != 2 && campos.Length != 3)
                        throw new ProtocoloInvalidoException("Formato de perfil inválido.");
                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.Perfil,
                        Apelido = ValidarApelido(campos[1]),
                        Texto = campos.Length == 3 ? campos[2] : null
                    };

                case "SAIR":
                    VerificarQuantidade(campos, 2);

                    return new ComandoProtocolo
                    {
                        Tipo = TipoComando.Sair,
                        Apelido = ValidarApelido(campos[1])
                    };

                default:
                    throw new ProtocoloInvalidoException(
                        "Comando desconhecido: " + comando);
            }
        }

        private static string ValidarIdMensagem(string id)
        {
            if (string.IsNullOrWhiteSpace(id) ||
                id.Contains("|") ||
                id.Contains("\r") ||
                id.Contains("\n"))
            {
                throw new ProtocoloInvalidoException(
                    "Identificador de mensagem inválido.");
            }

            return id;
        }

        public static string CodificarTexto(string texto)
        {
            if (texto == null)
                throw new ArgumentNullException(nameof(texto));

            return texto.Replace("%", "%25")
                        .Replace("|", "%7C")
                        .Replace("\r", "%0D")
                        .Replace("\n", "%0A");
        }

        public static string DecodificarTexto(string texto)
        {
            if (texto == null)
                throw new ArgumentNullException(nameof(texto));

            System.Text.StringBuilder saida =
                new System.Text.StringBuilder();

            for (int i = 0; i < texto.Length; i++)
            {
                if (texto[i] != '%')
                {
                    saida.Append(texto[i]);
                    continue;
                }

                if (i + 2 >= texto.Length)
                    throw new ProtocoloInvalidoException(
                        "Escape incompleto no texto.");

                string codigo = texto.Substring(i + 1, 2)
                    .ToUpperInvariant();

                switch (codigo)
                {
                    case "25": saida.Append('%'); break;
                    case "7C": saida.Append('|'); break;
                    case "0D": saida.Append('\r'); break;
                    case "0A": saida.Append('\n'); break;

                    default:
                        throw new ProtocoloInvalidoException(
                            "Escape desconhecido: %" + codigo);
                }

                i += 2;
            }

            return saida.ToString();
        }

        private static string ValidarApelido(string apelido)
        {
            if (string.IsNullOrWhiteSpace(apelido))
                throw new ProtocoloInvalidoException("Apelido vazio.");

            if (apelido.Trim() != apelido ||
                apelido.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
                apelido.Contains("%") ||
                apelido.Contains("|") ||
                apelido.Contains("\r") ||
                apelido.Contains("\n"))
            {
                throw new ProtocoloInvalidoException(
                    "Apelido invalido.");
            }

            return apelido;
        }

        private static void VerificarQuantidade(
            string[] campos, int esperada)
        {
            if (campos.Length != esperada)
            {
                throw new ProtocoloInvalidoException(
                    "Quantidade de campos invalida. Esperados: "
                    + esperada + ".");
            }
        }
    }
}