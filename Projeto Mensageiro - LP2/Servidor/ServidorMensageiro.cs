using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using Projeto_Mensageiro___LP2.Classes;
using Projeto_Mensageiro___LP2.Comunicacao;

namespace Projeto_Mensageiro___LP2.Servidor
{
    internal class ServidorMensageiro
    {
        private readonly object bloqueioProcessamento = new object();
        private GerenciadorDeUsuarios gerenciador;
        private ServicoDeHistorico historico;
        private string pastaArquivos;
        private string pastaPerfis;
        private readonly object bloqueioNaoLidas = new object();
        private readonly HashSet<string> contatosNaoLidos =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private string caminhoNaoLidas;

        public ServidorMensageiro(
            GerenciadorDeUsuarios gerenciador,
            ServicoDeHistorico historico)
            : this(gerenciador, historico, null)
        {
        }

        // Construtor usado nos testes para evitar dados reais em AppData.
        internal ServidorMensageiro(
            GerenciadorDeUsuarios gerenciador,
            ServicoDeHistorico historico,
            string pastaBase)
        {
            this.gerenciador = gerenciador
                ?? throw new ArgumentNullException(nameof(gerenciador));
            this.historico = historico
                ?? throw new ArgumentNullException(nameof(historico));

            string pasta = string.IsNullOrWhiteSpace(pastaBase)
                ? Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                    "MensageiroCompartilhado")
                : pastaBase;

            pastaArquivos = Path.Combine(pasta, "Arquivos");
            Directory.CreateDirectory(pasta);
            Directory.CreateDirectory(pastaArquivos);
            pastaPerfis = Path.Combine(pasta, "Perfis");
            Directory.CreateDirectory(pastaPerfis);

            caminhoNaoLidas = Path.Combine(pasta, "nao_lidas.txt");
            CarregarNaoLidas();

            Console.WriteLine("Pasta de arquivos: " + pastaArquivos);
        }

        public string Processar(string linha)
        {
            lock (bloqueioProcessamento)
            {
                return ProcessarComando(linha);
            }
        }

        private string ProcessarComando(string linha)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(linha))
                    throw new ProtocoloInvalidoException("A linha esta vazia.");

                ComandoProtocolo comando =
                    AnalisadorProtocolo.Analisar(linha);

                switch (comando.Tipo)
                {
                    case TipoComando.Login:
                        return Login(comando.Apelido);

                    case TipoComando.Enviar:
                        return Enviar(comando);

                    case TipoComando.EnviarArquivo:
                    case TipoComando.EnviarAudio:
                        return EnviarArquivo(comando);

                    case TipoComando.BaixarAudio:
                        return BaixarAudio(comando);

                    case TipoComando.Listar:
                        return Listar(
                            comando.Apelido,
                            comando.Destinatario
                        );

                    case TipoComando.ListarNaoLidas:
                        return ListarNaoLidas(comando.Apelido);

                    case TipoComando.MarcarLida:
                        return MarcarComoLida(comando.Apelido, comando.Destinatario);

                    case TipoComando.Perfil:
                        return ProcessarPerfil(comando.Apelido, comando.Texto);

                    case TipoComando.Sair:
                        return Sair(comando.Apelido);

                    case TipoComando.ListarUsuarios:
                        return ListarUsuarios(comando.Apelido);

                    case TipoComando.AdicionarContato:
                        return AdicionarContato(comando.Apelido, comando.Destinatario);

                    case TipoComando.Excluir:
                        return Excluir(comando);

                    case TipoComando.Encaminhar:
                        return Encaminhar(comando);

                    default:
                        return "ERRO|COMANDO_INVALIDO";
                }
            }
            catch (ProtocoloInvalidoException erro)
            {
                return "ERRO|PROTOCOLO_INVALIDO|" + erro.Message;
            }
            catch (IOException erro)
            {
                Console.WriteLine(erro.Message);
                return "ERRO|FALHA_DE_ARQUIVO";
            }
            catch (UnauthorizedAccessException erro)
            {
                Console.WriteLine(erro.Message);
                return "ERRO|ACESSO_NEGADO";
            }
            catch (FormatException erro)
            {
                Console.WriteLine(erro.Message);
                return "ERRO|FORMATO_INVALIDO";
            }
            catch (ArgumentException erro)
            {
                return "ERRO|ARGUMENTO_INVALIDO|" + erro.Message;
            }
            catch (InvalidOperationException erro)
            {
                return "ERRO|OPERACAO_INVALIDA|" + erro.Message;
            }
        }

        private string Login(string apelido)
        {
            Usuario usuario = gerenciador.Buscar(apelido);

            if (usuario == null)
            {
                usuario = new Usuario(
                    apelido, gerenciador.Listar().Count + 1);

                gerenciador.Cadastrar(usuario);
            }

            if (usuario.Online)
                return "ERRO|USUARIO_JA_ONLINE";

            historico.Guardar(
                new MensagemSistema(
                    usuario, TipoAvisoSistema.Entrada));

            usuario.Entrar();

            return "OK|LOGIN|" + usuario.Apelido;
        }


        private string Enviar(ComandoProtocolo comando)
        {
            Usuario remetente =
                gerenciador.Buscar(comando.Remetente);

            if (remetente == null || !remetente.Online)
                return "ERRO|REMETENTE_NAO_CONECTADO";

            Usuario destinatario =
                gerenciador.Buscar(comando.Destinatario);

            if (destinatario == null)
                return "ERRO|DESTINATARIO_INEXISTENTE";

            if (remetente.Equals(destinatario))
                return "ERRO|DESTINATARIO_INVALIDO";

            Mensagem mensagem = new MensagemTexto(
                remetente,
                destinatario,
                comando.Texto,
                comando.DataHora.Value
            );

            historico.Guardar(mensagem);

            RegistrarNaoLida(
                destinatario.Apelido,
                remetente.Apelido
            );

            return "OK|ENVIAR|Mensagem registrada.";
        }



        private string EnviarArquivo(ComandoProtocolo comando)
        {
            Usuario remetente =
                gerenciador.Buscar(comando.Remetente);

            if (remetente == null || !remetente.Online)
                return "ERRO|REMETENTE_NAO_CONECTADO";

            Usuario destinatario =
                gerenciador.Buscar(comando.Destinatario);

            if (destinatario == null)
                return "ERRO|DESTINATARIO_INEXISTENTE";

            if (remetente.Equals(destinatario))
                return "ERRO|DESTINATARIO_INVALIDO";

            if (comando.DadosArquivo == null ||
                comando.DadosArquivo.Length == 0)
            {
                return "ERRO|ARQUIVO_VAZIO";
            }

            if (comando.DadosArquivo.Length > 5 * 1024 * 1024)
                return "ERRO|ARQUIVO_MUITO_GRANDE";

            bool ehAudio = comando.Tipo == TipoComando.EnviarAudio;
            int duracao = 0;
            if (ehAudio && !ComunicacaoCompartilhada.FormatoAudio.TentarDuracao(comando.DadosArquivo, out duracao))
                return "ERRO|AUDIO_INVALIDO";

            string nomeOriginal = Path.GetFileName(
                comando.NomeArquivo);

            if (string.IsNullOrWhiteSpace(nomeOriginal))
                return "ERRO|NOME_ARQUIVO_INVALIDO";

            string extensao = Path.GetExtension(nomeOriginal);

            extensao = new string(
                extensao.Where(c =>
                    char.IsLetterOrDigit(c) || c == '.').ToArray());

            string identificador =
                Guid.NewGuid().ToString("N") + extensao;

            string caminhoCompleto = Path.Combine(
                pastaArquivos, identificador);

            try
            {
                File.WriteAllBytes(
                    caminhoCompleto, comando.DadosArquivo);

                Console.WriteLine("Arquivo salvo em: " + caminhoCompleto);

                MensagemArquivo mensagem = ehAudio
                    ? (MensagemArquivo)new MensagemAudio(remetente, destinatario,
                        identificador, duracao, comando.DataHora.Value)
                    : new MensagemArquivo(remetente, destinatario, comando.Texto,
                        nomeOriginal, identificador, comando.DataHora.Value);

                historico.Guardar(mensagem);

                RegistrarNaoLida(
                    destinatario.Apelido,
                    remetente.Apelido
                );

                return ehAudio ? "OK|ENVIARAUDIO|Audio registrado." : "OK|ENVIARARQUIVO|Arquivo recebido e registrado.";
            }
            catch (Exception)
            {
                if (File.Exists(caminhoCompleto))
                    File.Delete(caminhoCompleto);

                return "ERRO|FALHA_AO_SALVAR_ARQUIVO";
            }
        }


        private string BaixarAudio(ComandoProtocolo comando)
        {
            Usuario usuario = gerenciador.Buscar(comando.Apelido);
            if (usuario == null || !usuario.Online) return "ERRO|USUARIO_NAO_CONECTADO";
            MensagemAudio audio = historico.Listar().OfType<MensagemAudio>()
                .FirstOrDefault(m => m.Id.Equals(comando.IdMensagem, StringComparison.OrdinalIgnoreCase));
            if (audio == null) return "ERRO|MENSAGEM_NAO_ENCONTRADA";
            if (!usuario.Equals(audio.Remetente) && !usuario.Equals(audio.Destinatario))
                return "ERRO|SEM_PERMISSAO_PARA_AUDIO";

            string nome = audio.IdentificadorArquivo;
            if (string.IsNullOrEmpty(nome) || Path.GetFileName(nome) != nome ||
                !nome.EndsWith(".wav", StringComparison.OrdinalIgnoreCase))
                return "ERRO|AUDIO_INVALIDO";
            string caminho = Path.Combine(pastaArquivos, nome);
            if (!File.Exists(caminho)) return "ERRO|ARQUIVO_NAO_ENCONTRADO";
            if (new FileInfo(caminho).Length > 5 * 1024 * 1024)
                return "ERRO|AUDIO_INVALIDO";
            byte[] dados = File.ReadAllBytes(caminho);
            int duracao;
            if (!ComunicacaoCompartilhada.FormatoAudio.TentarDuracao(dados, out duracao))
                return "ERRO|AUDIO_INVALIDO";
            return "OK|BAIXARAUDIO|" + Convert.ToBase64String(dados);
        }

        private string Listar(string apelido, string contato)
        {
            Usuario usuario = gerenciador.Buscar(apelido);

            if (usuario == null || !usuario.Online)
                return "ERRO|USUARIO_NAO_CONECTADO";

            IEnumerable<Mensagem> mensagens;

            if (contato == null)
            {
                mensagens = historico.Listar()
                    .Where(m => m is MensagemSistema ||
                        usuario.Equals(m.Remetente) || usuario.Equals(m.Destinatario))
                    .OrderBy(m => m.DataHora);
            }
            else
            {
                Usuario outro = gerenciador.Buscar(contato);
                if (outro == null)
                    return "ERRO|DESTINATARIO_INEXISTENTE";
                if (usuario.Equals(outro))
                    return "ERRO|DESTINATARIO_INVALIDO";

                Conversa conversa = new Conversa(usuario, outro);
                List<Mensagem> todas = historico.Listar();
                foreach (Mensagem mensagem in RelatoriosLinq.HistoricoEntre(
                    todas, usuario.Apelido, outro.Apelido))
                {
                    conversa.AdicionarMensagem(mensagem);
                }

                foreach (MensagemSistema aviso in todas.OfType<MensagemSistema>())
                {
                    if (conversa.Participa(aviso.UsuarioRelacionado) ||
                        conversa.Participa(aviso.Destinatario))
                        conversa.AdicionarMensagem(aviso);
                }

                mensagens = conversa.ObterMensagens();
            }

            if (!mensagens.Any())
                return "OK|LISTAR|Nenhuma mensagem encontrada.";

            return "OK|LISTAR|" +
                string.Join(Environment.NewLine,
                mensagens.Select(m => m.ToString()));
        }



        private string ListarUsuarios(string apelido)
        {
            Usuario solicitante = gerenciador.Buscar(apelido);

            if (solicitante == null || !solicitante.Online)
                return "ERRO|USUARIO_NAO_CONECTADO";

            var usuarios = gerenciador.Listar()
                .Where(u =>
                    !u.Apelido.Equals(
                        apelido,
                        StringComparison.OrdinalIgnoreCase))
                .OrderBy(u => u.Apelido, StringComparer.OrdinalIgnoreCase)
                .ToList();

            string dados = string.Join("\n",
                usuarios.Select(u =>
                    u.Apelido + "|" + (u.Online ? "1" : "0") + "|" + LerFoto(u.Apelido)));

            string base64 = Convert.ToBase64String(
                System.Text.Encoding.UTF8.GetBytes(dados));

            return "OK|USUARIOS|" + base64;
        }


        private string CaminhoFoto(string apelido)
        {
            string nome = Convert.ToBase64String(Encoding.UTF8.GetBytes(apelido.ToUpperInvariant()))
                .Replace("/", "_").Replace("+", "-").TrimEnd('=');
            return Path.Combine(pastaPerfis, nome + ".png");
        }

        private string LerFoto(string apelido)
        {
            string caminho = CaminhoFoto(apelido);
            if (!File.Exists(caminho)) return "-";
            byte[] dados = File.ReadAllBytes(caminho);
            return dados.Length <= 65536 ? Convert.ToBase64String(dados) : "-";
        }

        private string ProcessarPerfil(string apelido, string foto)
        {
            Usuario usuario = gerenciador.Buscar(apelido);
            if (usuario == null || !usuario.Online)
                return "ERRO|USUARIO_NAO_CONECTADO";

            string caminho = CaminhoFoto(usuario.Apelido);
            if (foto == "-")
            {
                File.Delete(caminho);
            }
            else if (foto != null)
            {
                if (foto.Length > 87384)
                    return "ERRO|FOTO_INVALIDA";

                byte[] dados;
                try { dados = Convert.FromBase64String(foto); }
                catch (FormatException) { return "ERRO|FOTO_INVALIDA"; }

                // O cliente gera um PNG quadrado de 96 x 96.
                byte[] assinatura = { 137, 80, 78, 71, 13, 10, 26, 10 };
                if (dados.Length < 33 || dados.Length > 65536 ||
                    !dados.Take(8).SequenceEqual(assinatura) ||
                    !dados.Skip(12).Take(4).SequenceEqual(new byte[] { 73, 72, 68, 82 }) ||
                    !dados.Skip(16).Take(8).SequenceEqual(new byte[] { 0, 0, 0, 96, 0, 0, 0, 96 }))
                    return "ERRO|FOTO_INVALIDA";

                try
                {
                    using (var fluxo = new MemoryStream(dados))
                    using (var imagem = System.Drawing.Image.FromStream(fluxo, true, true))
                    using (var bitmap = new System.Drawing.Bitmap(imagem))
                    {
                        if (bitmap.Width != 96 || bitmap.Height != 96)
                            return "ERRO|FOTO_INVALIDA";
                        bitmap.Save(caminho, System.Drawing.Imaging.ImageFormat.Png);
                    }
                }
                catch (ArgumentException) { return "ERRO|FOTO_INVALIDA"; }
                catch (System.Runtime.InteropServices.ExternalException) { return "ERRO|FOTO_INVALIDA"; }
            }

            return "OK|PERFIL|" + LerFoto(usuario.Apelido);
        }

        private string AdicionarContato(string solicitanteApelido, string contatoApelido)
        {
            Usuario solicitante = gerenciador.Buscar(solicitanteApelido);

            if (solicitante == null || !solicitante.Online)
                return "ERRO|USUARIO_NAO_CONECTADO";

            if (string.Equals(solicitanteApelido, contatoApelido,
                StringComparison.OrdinalIgnoreCase))
                return "ERRO|NAO_PODE_ADICIONAR_A_SI_MESMO";

            Usuario contato = gerenciador.Buscar(contatoApelido);

            if (contato == null)
                return "ERRO|DESTINATARIO_INEXISTENTE";

            solicitante.AdicionarContato(contato);

            return "OK|ADICIONARCONTATO|" + contato.Apelido + "|" +
                (contato.Online ? "1" : "0");
        }

        private string Sair(string apelido)
        {
            Usuario usuario = gerenciador.Buscar(apelido);

            if (usuario == null || !usuario.Online)
                return "ERRO|USUARIO_NAO_CONECTADO";

            historico.Guardar(
                new MensagemSistema(
                    usuario, TipoAvisoSistema.Saida));

            usuario.Sair();

            return "OK|SAIR|" + usuario.Apelido;
        }

        private string Excluir(ComandoProtocolo comando)
        {
            Usuario solicitante = gerenciador.Buscar(comando.Apelido);

            if (solicitante == null || !solicitante.Online)
                return "ERRO|USUARIO_NAO_CONECTADO";

            Mensagem mensagem = historico.Listar()
                .FirstOrDefault(m =>
                    !(m is MensagemSistema) &&
                    string.Equals(
                        m.Id,
                        comando.IdMensagem,
                        StringComparison.OrdinalIgnoreCase));

            if (mensagem == null)
                return "ERRO|MENSAGEM_NAO_ENCONTRADA";

            bool participa =
                (mensagem.Remetente != null &&
                 mensagem.Remetente.Equals(solicitante)) ||
                (mensagem.Destinatario != null &&
                 mensagem.Destinatario.Equals(solicitante));

            if (!participa)
                return "ERRO|SEM_PERMISSAO_PARA_EXCLUIR";

            string remetente = mensagem.Remetente.Apelido;
            string destinatario = mensagem.Destinatario.Apelido;

            MensagemArquivo arquivo = mensagem as MensagemArquivo;
            string identificadorArquivo = arquivo == null
                ? null
                : arquivo.IdentificadorArquivo;

            if (!historico.Excluir(comando.IdMensagem))
                return "ERRO|FALHA_AO_EXCLUIR";


            if (!string.IsNullOrWhiteSpace(identificadorArquivo))
            {
                bool arquivoAindaUtilizado = historico.Listar()
                    .OfType<MensagemArquivo>()
                    .Any(m => string.Equals(
                        m.IdentificadorArquivo,
                        identificadorArquivo,
                        StringComparison.OrdinalIgnoreCase));

                if (!arquivoAindaUtilizado)
                {
                    string caminho = Path.Combine(
                        pastaArquivos,
                        Path.GetFileName(identificadorArquivo));

                    if (File.Exists(caminho))
                        File.Delete(caminho);
                }
            }

            return "OK|EXCLUIR|" + comando.IdMensagem + "|" +
                   remetente + "|" + destinatario;
        }

        private string Encaminhar(ComandoProtocolo comando)
        {
            Usuario remetente = gerenciador.Buscar(comando.Apelido);

            if (remetente == null || !remetente.Online)
                return "ERRO|USUARIO_NAO_CONECTADO";

            Mensagem original = historico.Listar()
                .FirstOrDefault(m =>
                    !(m is MensagemSistema) &&
                    string.Equals(
                        m.Id,
                        comando.IdMensagem,
                        StringComparison.OrdinalIgnoreCase));

            if (original == null)
                return "ERRO|MENSAGEM_NAO_ENCONTRADA";

            bool participa =
                (original.Remetente != null &&
                 original.Remetente.Equals(remetente)) ||
                (original.Destinatario != null &&
                 original.Destinatario.Equals(remetente));

            if (!participa)
                return "ERRO|SEM_PERMISSAO_PARA_ENCAMINHAR";

            if (string.Equals(
                comando.Apelido,
                comando.Destinatario,
                StringComparison.OrdinalIgnoreCase))
            {
                return "ERRO|DESTINATARIO_INVALIDO";
            }

            Usuario destinatario =
                gerenciador.Buscar(comando.Destinatario);

            if (destinatario == null)
                return "ERRO|DESTINATARIO_INEXISTENTE";

            if (remetente.Equals(destinatario))
                return "ERRO|DESTINATARIO_INVALIDO";

            MensagemArquivo arquivoOriginal =
                original as MensagemArquivo;

            Mensagem encaminhada;

            MensagemAudio audioOriginal = original as MensagemAudio;
            if (audioOriginal != null)
            {
                encaminhada = new MensagemAudio(remetente, destinatario,
                    audioOriginal.IdentificadorArquivo, audioOriginal.DuracaoSegundos, DateTime.Now);
            }
            else if (arquivoOriginal != null)
            {
                encaminhada = new MensagemArquivo(
                    remetente,
                    destinatario,
                    arquivoOriginal.Conteudo,
                    arquivoOriginal.NomeArquivo,
                    arquivoOriginal.IdentificadorArquivo,
                    DateTime.Now);
            }
            else
            {
                encaminhada = new MensagemTexto(
                    remetente,
                    destinatario,
                    original.Conteudo,
                    DateTime.Now);
            }

            historico.Guardar(encaminhada);

            RegistrarNaoLida(destinatario.Apelido,remetente.Apelido);

            return "OK|ENCAMINHAR|" + destinatario.Apelido;
        }
        private string CriarChaveNaoLida(string usuario, string contato)
        {
            return usuario + "|" + contato;
        }

        private void CarregarNaoLidas()
        {
            lock (bloqueioNaoLidas)
            {
                contatosNaoLidos.Clear();

                if (!File.Exists(caminhoNaoLidas))
                    return;

                foreach (string linha in File.ReadAllLines(caminhoNaoLidas))
                {
                    if (!string.IsNullOrWhiteSpace(linha))
                        contatosNaoLidos.Add(linha);
                }
            }
        }

        private void SalvarNaoLidas()
        {
            lock (bloqueioNaoLidas)
            {
                File.WriteAllLines(caminhoNaoLidas, contatosNaoLidos);
            }
        }

        private void RegistrarNaoLida(string destinatario, string remetente)
        {
            lock (bloqueioNaoLidas)
            {
                contatosNaoLidos.Add(
                    CriarChaveNaoLida(destinatario, remetente));

                SalvarNaoLidas();
            }
        }

        private string ListarNaoLidas(string apelido)
        {
            Usuario usuario = gerenciador.Buscar(apelido);

            if (usuario == null || !usuario.Online)
                return "ERRO|USUARIO_NAO_CONECTADO";

            List<string> contatos;

            lock (bloqueioNaoLidas)
            {
                contatos = contatosNaoLidos
                    .Where(chave =>
                        chave.StartsWith(
                            apelido + "|",
                            StringComparison.OrdinalIgnoreCase))
                    .Select(chave => chave.Substring(apelido.Length + 1))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }

            string dados = string.Join("\n", contatos);

            string base64 = Convert.ToBase64String(
                Encoding.UTF8.GetBytes(dados));

            return "OK|NAOLIDAS|" + base64;
        }

        private string MarcarComoLida(string apelido, string contato)
        {
            Usuario usuario = gerenciador.Buscar(apelido);

            if (usuario == null || !usuario.Online)
                return "ERRO|USUARIO_NAO_CONECTADO";

            lock (bloqueioNaoLidas)
            {
                contatosNaoLidos.Remove(
                    CriarChaveNaoLida(apelido, contato));

                SalvarNaoLidas();
            }

            return "OK|LIDA|" + contato;
        }
    }
}