# Mensageiro IF — LP2

Projeto de mensagens do IFSP, desenvolvido em C# com .NET Framework 4.7.2.

## Execução

1. Abra a solução `Projeto Mensageiro - LP2.sln` no Visual Studio 2022 e restaure os pacotes NuGet.
2. Inicie o projeto `Projeto Mensageiro - LP2` (console do servidor).
3. Abra o projeto `ClienteMensageiro` em duas ou três instâncias.
4. Selecione **Pasta compartilhada** ou **TCP** na tela de login e entre com apelidos diferentes.
5. Selecione um contato na lista lateral ou use a busca. Em Minha foto, escolha uma imagem PNG/JPG/BMP ou remova a foto; o servidor salva a miniatura e os contatos recebem a atualização. Envie texto e anexo, confira o histórico e teste a opção Histórico em tabela no menu de configuração.
6. Feche o cliente para sair. Ao iniciar novamente com o mesmo apelido, o histórico permanece disponível.

O canal é escolhido no login, sem alterar o código do formulário, do protocolo ou do domínio. O servidor aceita ambos os canais.

### Em computadores diferentes

Por padrão, o canal de arquivo usa a pasta MensageiroCompartilhado em %LOCALAPPDATA% e o TCP conecta a 127.0.0.1:5000. Para testar pela rede do laboratório, defina a variável de ambiente MENSAGEIRO_PASTA nos computadores envolvidos com o caminho da mesma pasta compartilhada (com permissão de leitura e escrita). No cliente TCP, defina MENSAGEIRO_IP com o endereço do servidor. Os anexos são abertos pela pasta compartilhada, inclusive no modo TCP. Reinicie o Visual Studio depois de configurar as variáveis.

### Relatórios

O servidor imprime a quantidade de mensagens por usuário ao iniciar. Para consultar o histórico completo sem iniciar outro servidor, abra o terminal na pasta que contém o executável do servidor e o arquivo historico.txt. Execute:

```powershell
& ".\Projeto Mensageiro - LP2.exe" --relatorios prova
```

O comando mostra a quantidade por remetente, as mensagens que contêm o termo e o histórico em ordem de data.

## Documentação e testes

- [Modelagem e protocolo](MODELAGEM.md)
- [Testes e consultas LINQ](TESTES_E_LINQ.md)
- [Execuções automatizadas](../../actions)

A suíte MSTest está na solução e pode ser executada pelo Gerenciador de Testes do Visual Studio.

O sistema usa apelidos para identificação, sem senha ou criptografia de transporte. É um projeto didático para ambiente controlado, não um mensageiro destinado ao uso público.

### Mensagens de voz
Selecione um contato e clique em ÁUDIO para gravar pelo microfone. Clique novamente para enviar; pressione Esc ou clique com o botão direito no botão de áudio para cancelar. A gravação termina automaticamente após cerca de 29 segundos. Use Reproduzir e Parar no balão. O servidor armazena o WAV e entrega o áudio somente a participantes da mensagem pelos dois canais. Requer microfone e saída de áudio no Windows.
