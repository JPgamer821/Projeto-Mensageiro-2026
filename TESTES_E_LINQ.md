# Testes unitários e consultas LINQ — Mensageiro IF

Esta branch acrescenta testes sem trocar a interface nem o fluxo normal de login e mensagens.

## Como iniciar cliente e servidor no Visual Studio (Windows)

1. Abra `Projeto Mensageiro - LP2.sln` no Visual Studio 2022.
2. Restaure os pacotes NuGet, se for solicitado, e instale o **.NET Framework 4.7.2 Developer Pack**, se estiver faltando.
3. Clique com botão direito na **solução** > **Configurar Projetos de Inicialização**.
4. Selecione **Vários projetos de inicialização** e marque **Start** para:
   - `Projeto Mensageiro - LP2` (servidor console);
   - `ClienteMensageiro` (login/interface).
   O projeto `ComunicacaoCompartilhada` é biblioteca e fica em **None**.
5. Use **F5** ou **Ctrl+F5**.
6. Depois do login do primeiro usuário, abra mais uma instância de `ClienteMensageiro\bin\Debug\ClienteMensageiro.exe` para conversar com outro apelido.

O servidor usa TCP na porta **5000** e arquivos em `%LOCALAPPDATA%\MensageiroCompartilhado`. O histórico principal usa `historico.txt` relativo à pasta de execução do servidor.

## Como executar os testes unitários

1. Abra **Teste > Gerenciador de Testes** (Test Explorer).
2. Compile a solução com **Ctrl+Shift+B**.
3. Clique em **Executar Todos**.
4. Abra o resultado de cada teste para ver entrada, resultado esperado e mensagem de falha.

Projeto de testes: `MensageiroIF.Tests` (MSTest, .NET Framework 4.7.2).

- `AnalisadorProtocoloTests.cs`: 11 testes de comandos, estrutura, datas e escapes.
- `RoteamentoTests.cs`: 4 testes de envio, autenticação, filtro de conversas e participantes.
- `ConsultasLinqTests.cs`: 3 testes de agrupamentos e ordenação.

**Total: 18 testes definidos.** Eles precisam ser executados no Visual Studio para confirmar quantos passam. Não foram executados na criação desta branch porque o ambiente de edição não possui compilador .NET Framework.

Os testes do servidor usam uma pasta temporária e um repositório em memória. Não sobrescrevem `usuarios.txt` nem o histórico real. Para isso, existem construtores internos que recebem um caminho alternativo, usados apenas nos testes.

## Relatórios com LINQ

Arquivo: `Projeto Mensageiro - LP2/Classes/RelatoriosLinq.cs`.

A classe `RelatoriosLinq` implementa:

1. `ContarPorRemetente(mensagens)`: `Where`, `GroupBy`, `Select`, `Count`, `OrderByDescending`; conta envios de cada usuário.
2. `ContarPorTipo(mensagens)`: agrupa por Texto, Arquivo, Sistema ou Outro.
3. `HistoricoEntre(mensagens, apelido1, apelido2)`: filtra a conversa entre duas pessoas e coloca as mensagens em ordem cronológica.

Exemplo de uso em código do servidor:

```csharp
var mensagens = historico.Listar();

foreach (var item in RelatoriosLinq.ContarPorRemetente(mensagens))
    Console.WriteLine(item.Apelido + ": " + item.Quantidade + " mensagens");

foreach (var item in RelatoriosLinq.ContarPorTipo(mensagens))
    Console.WriteLine(item.Tipo + ": " + item.Quantidade);

foreach (var mensagem in RelatoriosLinq.HistoricoEntre(mensagens, "ana", "bruno"))
    Console.WriteLine(mensagem);
```

**Observação:** essas consultas já podem ser invocadas pelo código e são exercitadas nos testes, mas ainda não foi acrescentada uma tela ou um comando de relatório na interface. Isso pode ser feito depois, caso o professor exija apresentação interativa.

O projeto já usava outras consultas LINQ em `Conversa.cs`, `ServidorMensageiro.cs` e `GerenciadorDeUsuarios.cs`. As três consultas novas tornam a parte de relatórios mais fácil de mostrar e justificar na apresentação.

## Pontos para revisar antes da entrega

- **Destinatário inexistente:** o enunciado diz que o servidor deve recusar, mas `ServidorMensageiro.Enviar` usa `ObterOuCadastrar`, criando o usuário. Isso ficou sinalizado, **sem alteração da regra existente**.
- Conferir se a documentação CRC e o diário de decisões estão coerentes com a implementação final.
- Documentar no diário o uso de IA nesta proposta: o que foi solicitado, o que a equipe aceitou, as mudanças feitas e o motivo.
- Após executar os testes, corrigir falhas reais em vez de apenas alterar as asserções para ficarem verdes.
