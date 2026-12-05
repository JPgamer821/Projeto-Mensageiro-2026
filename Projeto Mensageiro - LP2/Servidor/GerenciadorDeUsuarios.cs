
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Projeto_Mensageiro___LP2.Classes;

namespace Projeto_Mensageiro___LP2.Servidor
{
    internal class GerenciadorDeUsuarios
    {
        private readonly List<Usuario> usuarios =
            new List<Usuario>();

        private readonly string caminhoArquivo;

        public GerenciadorDeUsuarios()
            : this(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MensageiroCompartilhado", "usuarios.txt"))
        {
        }

        // Construtor usado em testes para isolar os dados em uma pasta temporaria.
        internal GerenciadorDeUsuarios(string caminhoArquivo)
        {
            if (string.IsNullOrWhiteSpace(caminhoArquivo))
                throw new ArgumentException("Informe o caminho do arquivo.", nameof(caminhoArquivo));

            this.caminhoArquivo = caminhoArquivo;

            string pasta = Path.GetDirectoryName(caminhoArquivo);
            if (!string.IsNullOrWhiteSpace(pasta))
                Directory.CreateDirectory(pasta);

            CarregarUsuarios();
        }

        private void CarregarUsuarios()
        {
            if (!File.Exists(caminhoArquivo))
                return;

            try
            {
                string[] linhas = File.ReadAllLines(
                    caminhoArquivo,
                    Encoding.UTF8
                );

                int id = 1;

                foreach (string linha in linhas)
                {
                    string apelido = linha.Trim();

                    if (string.IsNullOrWhiteSpace(apelido))
                        continue;

                    if (apelido.Contains("|") ||
                        apelido.Contains("%") ||
                        apelido.Contains("\r") ||
                        apelido.Contains("\n"))
                        continue;

                    if (Buscar(apelido) != null)
                        continue;

                    Usuario usuario = new Usuario(apelido, id);

                    usuarios.Add(usuario);

                    id++;
                }

                Console.WriteLine(
                    usuarios.Count + " usuário(s) carregado(s)."
                );
            }
            catch (Exception erro)
            {
                Console.WriteLine(
                    "Erro ao carregar usuários: " + erro.Message
                );
            }
        }

        private void SalvarUsuarios()
        {
            try
            {
                Directory.CreateDirectory(
                    Path.GetDirectoryName(caminhoArquivo)
                );

                File.WriteAllLines(
                    caminhoArquivo,
                    usuarios
                        .OrderBy(u => u.Apelido)
                        .Select(u => u.Apelido),
                    Encoding.UTF8
                );
            }
            catch (Exception erro)
            {
                Console.WriteLine(
                    "Erro ao salvar usuários: " + erro.Message
                );
            }
        }

        public void Cadastrar(Usuario usuario)
        {
            if (usuario == null)
                throw new ArgumentNullException(nameof(usuario));

            if (Buscar(usuario.Apelido) != null)
                throw new InvalidOperationException(
                    "Este apelido já está cadastrado."
                );

            usuarios.Add(usuario);

            SalvarUsuarios();
        }

        public Usuario Buscar(string apelido)
        {
            return usuarios.FirstOrDefault(u =>
                u.Apelido.Equals(
                    apelido,
                    StringComparison.OrdinalIgnoreCase
                )
            );
        }

        public Usuario ObterOuCadastrar(string apelido)
        {
            Usuario usuario = Buscar(apelido);

            if (usuario != null)
                return usuario;

            usuario = new Usuario(
                apelido,
                usuarios.Count + 1
            );

            Cadastrar(usuario);

            return usuario;
        }

        public List<Usuario> Listar()
        {
            return new List<Usuario>(usuarios);
        }
    }
}
