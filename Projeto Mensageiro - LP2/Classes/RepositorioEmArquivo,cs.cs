
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using Projeto_Mensageiro___LP2.Comunicacao;

namespace Projeto_Mensageiro___LP2.Classes
{
    internal class RepositorioEmArquivo : IRepositorioDeMensagens
    {
        private readonly string caminho;

        public RepositorioEmArquivo(string caminho)
        {
            this.caminho = caminho;

            if (!File.Exists(caminho))
                File.WriteAllText(caminho, "");
        }

        public void Guardar(Mensagem mensagem)
        {
            if (mensagem == null)
                throw new ArgumentNullException(nameof(mensagem));

            File.AppendAllText(
                caminho,
                Serializar(mensagem) + Environment.NewLine,
                Encoding.UTF8);
        }

        public List<Mensagem> Listar()
        {
            List<Mensagem> mensagens = new List<Mensagem>();

            Dictionary<string, Usuario> usuarios =
                new Dictionary<string, Usuario>(
                    StringComparer.OrdinalIgnoreCase);

            string[] linhas = File.ReadAllLines(caminho, Encoding.UTF8);

            foreach (string linha in linhas)
            {
                if (string.IsNullOrWhiteSpace(linha))
                    continue;

                string[] partes = linha.Split('|');

                DateTime data;
                if (partes.Length < 2 || !DateTime.TryParseExact(
                    partes[1], "o", CultureInfo.InvariantCulture,
                    DateTimeStyles.RoundtripKind, out data))
                {
                    throw new FormatException("Data inválida no histórico.");
                }

                if (partes[0] == "TEXTO" &&
                    (partes.Length == 5 || partes.Length == 6))
                {
                    Usuario remetente = ObterUsuario(usuarios, partes[2]);
                    Usuario destinatario = ObterUsuario(usuarios, partes[3]);

                    string conteudo =
                        AnalisadorProtocolo.DecodificarTexto(partes[4]);

                    string id = partes.Length == 6
                        ? partes[5]
                        : GerarIdLegado(linha);

                    mensagens.Add(new MensagemTexto(
                        remetente, destinatario, conteudo, data, id));
                }
                else if (partes[0] == "AUDIO" && partes.Length == 7)
                {
                    Usuario remetente = ObterUsuario(usuarios, partes[2]);
                    Usuario destinatario = ObterUsuario(usuarios, partes[3]);
                    mensagens.Add(new MensagemAudio(remetente, destinatario,
                        AnalisadorProtocolo.DecodificarTexto(partes[4]),
                        int.Parse(partes[5], CultureInfo.InvariantCulture), data, partes[6]));
                }
                else if (partes[0] == "ARQUIVO" &&
                         (partes.Length == 6 ||
                          partes.Length == 7 ||
                          partes.Length == 8))
                {
                    Usuario remetente = ObterUsuario(usuarios, partes[2]);
                    Usuario destinatario = ObterUsuario(usuarios, partes[3]);

                    string conteudo =
                        AnalisadorProtocolo.DecodificarTexto(partes[4]);

                    string nomeArquivo =
                        AnalisadorProtocolo.DecodificarTexto(partes[5]);

                    string identificador = partes.Length >= 7
                        ? AnalisadorProtocolo.DecodificarTexto(partes[6])
                        : "";

                    string id = partes.Length == 8
                        ? partes[7]
                        : GerarIdLegado(linha);

                    mensagens.Add(new MensagemArquivo(
                        remetente,
                        destinatario,
                        conteudo,
                        nomeArquivo,
                        identificador,
                        data,
                        id));
                }
                else if (partes[0] == "SISTEMA" && partes.Length == 6)
                {
                    Usuario destinatario = partes[2] == ""
                        ? null
                        : ObterUsuario(usuarios, partes[2]);

                    TipoAvisoSistema tipo =
                        (TipoAvisoSistema)Enum.Parse(
                            typeof(TipoAvisoSistema), partes[3]);

                    Usuario relacionado = partes[4] == ""
                        ? null
                        : ObterUsuario(usuarios, partes[4]);

                    string conteudo =
                        AnalisadorProtocolo.DecodificarTexto(partes[5]);

                    if (tipo == TipoAvisoSistema.Geral)
                    {
                        mensagens.Add(new MensagemSistema(
                            conteudo, destinatario, data));
                    }
                    else
                    {
                        mensagens.Add(new MensagemSistema(
                            relacionado, tipo, data));
                    }
                }
                else
                {
                    throw new FormatException(
                        "Registro inválido no histórico: " + linha);
                }
            }

            return mensagens;
        }

        public bool Excluir(string id)
        {
            if (string.IsNullOrWhiteSpace(id))
                return false;

            List<Mensagem> mensagens = Listar();

            int quantidadeAnterior = mensagens.Count;

            mensagens.RemoveAll(m =>
                !(m is MensagemSistema) &&
                string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));

            if (mensagens.Count == quantidadeAnterior)
                return false;

            List<string> linhas = mensagens
                .Select(Serializar)
                .ToList();

            File.WriteAllLines(caminho, linhas, Encoding.UTF8);

            return true;
        }

        private string Serializar(Mensagem mensagem)
        {
            string data = mensagem.DataHora.ToString(
                "o", CultureInfo.InvariantCulture);

            MensagemSistema sistema = mensagem as MensagemSistema;
            MensagemArquivo arquivo = mensagem as MensagemArquivo;
            MensagemTexto texto = mensagem as MensagemTexto;

            if (sistema != null)
            {
                string destinatario = sistema.Destinatario == null
                    ? ""
                    : sistema.Destinatario.Apelido;

                string relacionado = sistema.UsuarioRelacionado == null
                    ? ""
                    : sistema.UsuarioRelacionado.Apelido;

                return "SISTEMA|" + data + "|" +
                       destinatario + "|" +
                       sistema.Tipo + "|" +
                       relacionado + "|" +
                       AnalisadorProtocolo.CodificarTexto(
                           sistema.Conteudo);
            }

            MensagemAudio audio = mensagem as MensagemAudio;
            if (audio != null)
            {
                return "AUDIO|" + data + "|" + audio.Remetente.Apelido + "|" +
                    audio.Destinatario.Apelido + "|" +
                    AnalisadorProtocolo.CodificarTexto(audio.IdentificadorArquivo) + "|" +
                    audio.DuracaoSegundos.ToString(CultureInfo.InvariantCulture) + "|" + audio.Id;
            }

            if (arquivo != null)
            {
                return "ARQUIVO|" + data + "|" +
                       arquivo.Remetente.Apelido + "|" +
                       arquivo.Destinatario.Apelido + "|" +
                       AnalisadorProtocolo.CodificarTexto(
                           arquivo.Conteudo) + "|" +
                       AnalisadorProtocolo.CodificarTexto(
                           arquivo.NomeArquivo) + "|" +
                       AnalisadorProtocolo.CodificarTexto(
                           arquivo.IdentificadorArquivo) + "|" +
                       arquivo.Id;
            }

            if (texto != null)
            {
                return "TEXTO|" + data + "|" +
                       texto.Remetente.Apelido + "|" +
                       texto.Destinatario.Apelido + "|" +
                       AnalisadorProtocolo.CodificarTexto(
                           texto.Conteudo) + "|" +
                       texto.Id;
            }

            throw new NotSupportedException(
                "Tipo de mensagem não suportado.");
        }

        private string GerarIdLegado(string linha)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] dados = Encoding.UTF8.GetBytes(linha);
                byte[] hash = sha.ComputeHash(dados);

                return BitConverter.ToString(hash)
                    .Replace("-", "")
                    .ToLowerInvariant();
            }
        }

        private Usuario ObterUsuario(
            Dictionary<string, Usuario> usuarios,
            string apelido)
        {
            if (!usuarios.ContainsKey(apelido))
            {
                usuarios[apelido] = new Usuario(
                    apelido, usuarios.Count + 1);
            }

            return usuarios[apelido];
        }
    }
}
