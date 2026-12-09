# Testes unitários e consultas LINQ — Mensageiro IF

## Onde estão os códigos?

- `MensageiroIF.Tests/AnalisadorProtocoloTests.cs`: 16 testes sobre os comandos de texto, datas, apelidos, escapes e anexos.
- `MensageiroIF.Tests/RoteamentoTests.cs`: 7 testes sobre login, envio, destinatário, histórico e saída.
- `MensageiroIF.Tests/ConsultasLinqTests.cs`: 5 testes para os relatórios LINQ.
- `Projeto Mensageiro - LP2/Classes/RelatoriosLinq.cs`: três consultas LINQ reutilizáveis.

**Total: 28 métodos de teste.** Os testes são cenários propostos. Precisam ser executados antes de considerar a etapa concluída.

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
5. Execute com `F5` ou `Ctrl+F5`.
6. Para conversar entre dois usuários no mesmo computador, abra outra instância do projeto `ClienteMensageiro` via botão direito **Depurar > Iniciar Nova Instância**.

## As três consultas LINQ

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

As consultas são código reutilizável e estão ligadas ao projeto por meio de seu `.csproj`, mas **não foram colocadas na interface gráfica**. Isso pode ser feito numa futura etapa se o grupo quiser mostrar relatórios na tela.

O servidor já usa LINQ em outros pontos, como `Where`, `Select`, `FirstOrDefault` e `Any`. Os relatórios acrescentam exemplos claros de `GroupBy`.

## Atenções para o grupo

- O servidor usa `ObterOuCadastrar` ao enviar para um destinatário que ainda não foi cadastrado. A regra foi **mantida** nesta proposta. Confiram se ela bate com a exigência do professor.
- A interface gráfica e o protocolo de comunicação existentes não foram modificados.
- A branch mantém a versão principal intacta até o grupo revisar e aprovar o PR.
- Registrem no diário da disciplina quais recursos de IA ajudaram na elaboração dos testes e consultas, e expliquem o que vocês revisaram.
