# Testes unitários e consultas LINQ — Mensageiro IF

## Onde estão os códigos?

- `MensageiroIF.Tests/AnalisadorProtocoloTests.cs`: 16 testes sobre os comandos de texto, datas, apelidos, escapes e anexos.
- `MensageiroIF.Tests/RoteamentoTests.cs`: 14 testes sobre login, envio, destinatário, histórico, saída e foto de perfil.
- `MensageiroIF.Tests/ConsultasLinqTests.cs`: 7 testes para os relatórios LINQ.
- `Projeto Mensageiro - LP2/Classes/RelatoriosLinq.cs`: cinco consultas LINQ reutilizáveis.

- `MensageiroIF.Tests/CanalEPersistenciaTests.cs`: 4 testes de comunicação por arquivo, TCP, persistência e igualdade de usuários.

- `MensageiroIF.Tests/InterfaceTests.cs`: dois testes de interface em Windows: seleção de canal no login, e chat com canal simulado, busca, troca de conversa, envio, foto e captura.

- `MensageiroIF.Tests/AudioTests.cs`: 5 testes de WAV, roteamento, download autorizado, encaminhamento e persistência.

**Total: 48 métodos de teste.** Execute a suíte no Visual Studio ou confira o resultado no GitHub Actions.

## Como rodar os testes no Visual Studio

1. Abra `Projeto Mensageiro - LP2.sln` no **Visual Studio 2022** (Windows).
2. Se necessário, instale o **.NET Framework 4.7.2 Developer Pack** e restaure os pacotes **NuGet**.
3. Vá em **Compilar > Compilar Solução** (`Ctrl+Shift+B`).
4. Abra **Teste > Gerenciador de Testes** (Test Explorer).
5. Clique em **Executar Todos** e confira quais testes passaram ou falharam.
6. Clique em um resultado individual para ler o erro e ver a linha correspondente.

O projeto de testes usa **MSTest** e referencia o projeto do servidor, em `.NET Framework 4.7.2`.

**Importante:** o teste de roteamento usa diretórios temporários, sem escrever em `%LOCALAPPDATA%\MensageiroCompartilhado` do usuário, e um `RepositorioEmMemoria`. Para isso, foram adicionados construtores internos opcionais aos dois gerenciadores. O modo normal de execução continua usando os mesmos diretórios anteriores.

## Como executar o mensageiro manualmente

1. Na solução, selecione **Configurar Projetos de Inicialização**.
2. Escolha **Vários projetos de inicialização**.
3. Marque `Start` para `Projeto Mensageiro - LP2` (servidor Console) e `ClienteMensageiro` (janela de login).
4. Deixe `ComunicacaoCompartilhada` e `MensageiroIF.Tests` como `None`.
5. Execute com `F5` ou `Ctrl+F5`. Na tela de login, escolha Pasta compartilhada ou TCP.
6. Para conversar entre dois usuários no mesmo computador, abra outra instância do projeto `ClienteMensageiro` via botão direito **Depurar > Iniciar Nova Instância**.

## As consultas LINQ

Na classe `RelatoriosLinq`:

1. **MensagensPorRemetente:** usa `Where`, `GroupBy`, `Count`, `Select`, `OrderByDescending` e `ThenBy`. Conta as mensagens enviadas por cada usuário (sem contabilizar avisos de sistema).
2. **MensagensPorTipo:** usa `GroupBy` e `Count` para separar texto, arquivo e avisos do sistema.
3. **HistoricoEntre:** usa `Where` e `OrderBy` para filtrar as mensagens trocadas entre dois apelidos e colocá-las em ordem cronológica.

### Exemplo de uso dos relatórios

Depois de obter um `ServicoDeHistorico historico` no código do servidor:

```csharp
var mensagens = historico.Listar();

foreach (var item in RelatoriosLinq.MensagensPorRemetente(mensagens))
    Console.WriteLine(item.Apelido + ": " + item.Total + " mensagens");

foreach (var item in RelatoriosLinq.MensagensPorTipo(mensagens))
    Console.WriteLine(item.Tipo + ": " + item.Total);

foreach (var mensagem in RelatoriosLinq.HistoricoEntre(mensagens, "joao", "maria"))
    Console.WriteLine(mensagem);
```

O console do servidor exibe a contagem de mensagens por usuário ao iniciar. Para gerar os três relatórios da Aula 14 com o histórico real, execute o servidor com o argumento `--relatorios` no mesmo diretório do histórico. Um segundo argumento permite alterar o termo de busca (padrão: `prova`).

O servidor já usa LINQ em outros pontos, como `Where`, `Select`, `FirstOrDefault` e `Any`. Os relatórios acrescentam exemplos claros de `GroupBy`.

## Atenções para o grupo

- O servidor rejeita destinatários não cadastrados, mas permite mensagens a usuários cadastrados que estejam offline.
- Registrem no diário da disciplina quais recursos de IA ajudaram na elaboração dos testes e consultas, e expliquem o que vocês revisaram.
