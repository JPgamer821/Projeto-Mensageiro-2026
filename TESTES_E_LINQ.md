# Testes unitários e consultas LINQ — Mensageiro IF

## Onde estão os códigos?

- `MensageiroIF.Tests/AnalisadorProtocoloTests.cs`: 20 testes sobre os comandos de texto, datas, apelidos, escapes e anexos.
- `MensageiroIF.Tests/RoteamentoTests.cs`: 14 testes sobre login, envio, destinatário, histórico, saída e foto de perfil.
- `MensageiroIF.Tests/ConsultasLinqTests.cs`: 7 testes para os relatórios LINQ.
- `Projeto Mensageiro - LP2/Classes/RelatoriosLinq.cs`: cinco consultas LINQ reutilizáveis.

- `MensageiroIF.Tests/CanalEPersistenciaTests.cs`: 6 testes de comunicação por arquivo, TCP, persistência e igualdade de usuários.

- `MensageiroIF.Tests/InterfaceTests.cs`: dois testes de interface em Windows: seleção de canal no login, e chat com canal simulado, busca, troca de conversa, envio, foto e captura.

- `MensageiroIF.Tests/AudioTests.cs`: 5 testes de WAV, roteamento, download autorizado, encaminhamento e persistência.

**Total: 54 métodos de teste.** Execute a suíte no Visual Studio ou confira o resultado no GitHub Actions.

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

## Casos de teste do analisador — Aula 11

Os exemplos abaixo usam DATA = `2026-11-04T09:30:00.0000000Z`, no formato round-trip do protocolo real. Os resultados são expectativas verificadas pelas asserções dos testes correspondentes; confira a execução da versão atual no GitHub Actions.

| Caso | Entrada (DATA substituída pela data acima) | Resultado esperado | Método MSTest |
|---|---|---|---|
| Válido 1 | LOGIN\|joao | Comando Login; apelido joao | LoginValido_ExtraiApelido |
| Válido 2 | ENVIAR\|joao\|maria\|DATA\|Bom dia | Remetente, destinatário e texto extraídos | EnviarValido_ExtraiRemetenteDestinatarioEConteudo |
| Válido 3 | ENVIAR\|joao\|maria\|DATA\|Oi %7C 100%25%0ATudo bem? | Texto decodificado com barra, porcentagem e quebra de linha | TextoCodificado_PreservaBarraPorcentagemEQuebras |
| Inválido 1 | ENVIAR\|joao\|maria | ProtocoloInvalidoException | EnviarIncompleto_LancaErro |
| Inválido 2 | ENVIAR\|joao\|maria\|ontem\|Oi | ProtocoloInvalidoException | EnviarComDataInvalida_LancaErro |
| Inválido 3 | Linha com apenas espaços | ProtocoloInvalidoException | LinhaEmBranco_LancaErro |
| Inválido 4 | ENVIAR\|\|maria\|DATA\|Oi | ProtocoloInvalidoException | EnviarComRemetenteVazio_LancaErro |
| Inválido 5 | ENVIAR\|joao\|maria\|DATA\|Oi \| dia | ProtocoloInvalidoException; separador deve ser escapado | EnviarComBarraNaoEscapada_LancaErro |
| Inválido 6 | Linha com quebra de linha literal no conteúdo | ProtocoloInvalidoException; usar %0A | LinhaComQuebraNaoEscapada_LancaErro |
| Válido 4 | Comando enviar em minúsculas, espaços ao redor do comando e do texto | Comando aceito; espaços do texto preservados | Enviar_PreservaEspacosDoConteudo |

## Critérios de persistência — Aula 12

Os testes abaixo usam arquivos temporários próprios e não modificam o histórico real de um usuário. A conferência pela interface do cliente deve ser feita na demonstração, de preferência com uma cópia isolada dos dados.

| Critério da seção 9.2 | Resultado esperado | Teste automatizado |
|---|---|---|
| Histórico inexistente | Repositório inicia vazio | Repositorio_HistoricoNovoAppendReaberturaELinhaVazia |
| Três mensagens gravadas | Três linhas no formato de persistência | Repositorio_HistoricoNovoAppendReaberturaELinhaVazia |
| Reabrir histórico | Recuperar as três mensagens | Repositorio_HistoricoNovoAppendReaberturaELinhaVazia |
| Quarta mensagem | Quatro linhas e registros anteriores mantidos | Repositorio_HistoricoNovoAppendReaberturaELinhaVazia |
| Texto com barra | Conteúdo recuperado integralmente | Repositorio_HistoricoNovoAppendReaberturaELinhaVazia |
| Linha vazia | Ignorada sem exceção | Repositorio_HistoricoNovoAppendReaberturaELinhaVazia |
| Recurso liberado | Acesso exclusivo e exclusão do arquivo depois de leitura/escrita | Repositorio_LiberaArquivoAposGravarELer |

## Demonstração do canal por arquivo

Abra servidor e três clientes na pasta de teste, envie mensagens nos dois sentidos e confira a entrega automática, sem duplicação. Repita a comunicação selecionando TCP no login. O teste CanalArquivo_EntregaEmOrdem verifica a entrega em ordem e o consumo das linhas; CanalTcp_EnviaERecebePelaInterface verifica o transporte TCP pela mesma interface. A demonstração presencial de clientes reais e os testes com microfone físico são verificações manuais distintas dos testes automatizados.
