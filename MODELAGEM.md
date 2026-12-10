# Modelagem e protocolo — Mensageiro IF

Referência do código atual. A documentação abaixo descreve as classes e o protocolo efetivamente implementados; o diário de decisões e a defesa do projeto são entregas separadas.

## Fichas CRC e tabela de classes e responsabilidades

| Classe | Camada | Responsabilidades | Colaborações |
|---|---|---|---|
| Usuario | domínio | Conhece apelido, ID e estado online; entra, sai e mantém contatos; compara usuários por apelido | Usuario: para representar os contatos; Pessoa: para associação opcional |
| Pessoa | domínio | Conhece nome; associa um usuário | Usuario: para manter a associação |
| Mensagem (abstrata) | domínio | Conhece remetente, destinatário, data, conteúdo e identificador; valida dados comuns | Usuario: para identificar remetente e destinatário |
| MensagemTexto | domínio | Representa uma mensagem escrita | Mensagem: herda os dados comuns |
| MensagemArquivo | domínio | Conhece nome e identificador do anexo; representa mensagem com arquivo | Mensagem: herda os dados comuns |
| MensagemAudio | domínio | Representa mensagem de voz; conhece duração de 1 a 30 segundos | MensagemArquivo: reutiliza dados do anexo e valida duração |
| MensagemSistema | domínio | Representa aviso geral, de entrada ou de saída; conhece usuário relacionado | Mensagem: herda os dados comuns; Usuario: para identificar o usuário relacionado |
| Conversa | domínio | Conhece os dois participantes; valida pertencimento das mensagens e ordena histórico | Usuario: participantes; Mensagem: registros da conversa |
| ServicoDeHistorico | serviço | Guarda, lista, conta e exclui mensagens | IRepositorioDeMensagens: permite trocar a forma de armazenamento |
| RelatoriosLinq | domínio | Filtra, conta, agrupa e ordena o histórico | Mensagem: dados a consultar |
| RepositorioEmArquivo | infraestrutura | Persiste e recupera registros de texto, anexo, áudio e sistema | IRepositorioDeMensagens: contrato; Mensagem: registros; AnalisadorProtocolo: escape de conteúdo |
| RepositorioEmMemoria | infraestrutura | Guarda e consulta mensagens em memória | IRepositorioDeMensagens: contrato; Mensagem: registros |
| GerenciadorDeUsuarios | infraestrutura | Cadastra, busca, lista e persiste usuários | Usuario: objetos cadastrados |
| AnalisadorProtocolo | infraestrutura | Interpreta comandos; valida campos e escapes | ComandoProtocolo: resultado da análise; ProtocoloInvalidoException: erros |
| ComandoProtocolo | infraestrutura | Conhece o tipo e os campos de um comando analisado | TipoComando: enumeração |
| ServidorMensageiro | serviço | Processa login, roteamento, listagem, saída, anexos, áudio, avisos, contatos, perfis e notificações | GerenciadorDeUsuarios: busca usuários; ServicoDeHistorico: persiste e consulta; AnalisadorProtocolo: valida comandos; Conversa: organiza histórico |
| ICanalDeComunicacao | contratos | Define Enviar e Receber | Implementações de canal: fornecem o transporte |
| CanalArquivoBase / CanalArquivo | infraestrutura | Lê e escreve a fila de arquivos de texto com acesso exclusivo | ICanalDeComunicacao: contrato; FileStream: acesso ao arquivo |
| CanalArquivoCliente | infraestrutura | Envia comandos e recebe respostas da sessão pela pasta | ICanalDeComunicacao: contrato; CanalArquivoBase: filas de entrada e saída |
| CanalTcpCliente / ConexaoTcp | infraestrutura | Envia e recebe linhas codificadas via TCP | ICanalDeComunicacao: contrato; TcpClient e NetworkStream: transporte |
| CanalTcpServidor | infraestrutura | Aceita conexões TCP | TcpListener: escuta conexões |
| GerenciadorConexoesTcp | infraestrutura | Atende conexões, associa sessões e envia notificações | ConexaoTcp: transporte; ServidorMensageiro: processamento |
| ConfiguracaoCanal | infraestrutura | Lê endereço e pasta compartilhada | Variáveis de ambiente: configuração |
| IRepositorioDeMensagens | contratos | Define Guardar, Listar e Excluir | Repositorios em memória e arquivo: cumprem o contrato |
| ProtocoloInvalidoException | exceções | Indica linha de protocolo inválida | Exception: classe base |
| FormatoAudio | infraestrutura | Valida formato WAV PCM e calcula duração | Dados binários do áudio: inspeção do cabeçalho |
| GravadorAudio | infraestrutura | Grava e finaliza áudio WAV pelo Windows | API multimídia do Windows: captura de áudio |
| Form1 (login) | apresentação | Lê apelido, escolhe canal e solicita login | ICanalDeComunicacao: envia e recebe; FrmChat: abre o chat |
| FrmChat | apresentação | Exibe contatos, conversas em abas, mensagens, notificações, perfis, gravação/reprodução de voz e histórico em tabela; solicita operações | ICanalDeComunicacao: envia comandos e recebe respostas; GravadorAudio: grava voz |

## Relacionamentos

| Classe de origem | Classe de destino | Tipo | Multiplicidade | Justificativa |
|---|---|---|---|---|
| Usuario | Usuario | associação | 1 para 0..n | porque contatos são usuários que existem independentemente da lista. |
| Conversa | Usuario | agregação | 1 para 2 | porque os participantes são recebidos no construtor e sobrevivem à conversa. |
| Conversa | Mensagem | agregação | 1 para 0..n | porque o histórico recebe mensagens persistidas que podem existir fora da instância de Conversa. |
| Conversa | List de Mensagem | composição | 1 para 1 | porque a coleção é criada e mantida pela própria conversa. |
| GerenciadorDeUsuarios | Usuario | agregação | 1 para 0..n | porque os usuários cadastrados continuam representados no arquivo quando o gerenciador é encerrado. |
| ServicoDeHistorico | IRepositorioDeMensagens | agregação | 1 para 1 | porque recebe o repositório pelo construtor e não cria uma implementação concreta. |
| ServidorMensageiro | GerenciadorDeUsuarios | agregação | 1 para 1 | porque recebe o gerenciador pelo construtor. |
| ServidorMensageiro | ServicoDeHistorico | agregação | 1 para 1 | porque recebe o serviço pelo construtor. |
| Pessoa | Usuario | associação | 1 para 0..1 | porque a associação pode ser feita depois da criação dos objetos. |
| FrmChat | ICanalDeComunicacao | agregação | 1 para 1 | porque o formulário recebe o canal já escolhido e autenticado no login. |
| CanalArquivoCliente | CanalArquivoBase | composição | 1 para 2 | porque cria as filas de entrada e saída de sua própria sessão. |

Herança: MensagemTexto, MensagemSistema e MensagemArquivo são tipos de Mensagem. MensagemAudio é uma especialização de MensagemArquivo. A classe base concentra os dados e a validação comuns; os tipos derivados acrescentam o que é próprio de cada um. As interfaces ICanalDeComunicacao e IRepositorioDeMensagens separam o contrato de suas implementações. O domínio não depende de Windows Forms.

## Protocolo

Separador: barra vertical (`|`). Campos de texto escapam %, |, CR e LF como %25, %7C, %0D e %0A. O analisador usa Regex.IsMatch antes de Split, com limite de cinco campos para ENVIAR e oito para os demais (o oitavo detecta excesso de campos). Valida a estrutura da linha, depois aplica as regras de quantidade, apelido, data e conteúdo. Recusa campos faltando, datas inválidas, escapes desconhecidos e comandos não reconhecidos. Diferentemente do exemplo da Aula 11, a barra dentro do conteúdo é codificada como %7C, conforme a decisão inicial do grupo; uma barra literal não escapada é inválida. O Trim é aplicado ao comando e a validação do apelido, sem remover espaços intencionais do texto da mensagem. Datas usam o formato ISO 8601 round-trip (`o`). O prefixo ERRO identifica falha e OK identifica sucesso. A alternativa de usar ponto e vírgula também exigiria escape; não é o formato implementado.

| Comando | Formato da linha | Resposta de sucesso | Erros previstos | Exemplo |
|---|---|---|---|---|
| LOGIN | LOGIN\|apelido | OK\|LOGIN\|apelido | USUARIO_JA_ONLINE, PROTOCOLO_INVALIDO | LOGIN\|ana |
| ENVIAR | ENVIAR\|origem\|destino\|data\|texto | OK\|ENVIAR\|Mensagem registrada. | REMETENTE_NAO_CONECTADO, DESTINATARIO_INEXISTENTE, DESTINATARIO_INVALIDO, PROTOCOLO_INVALIDO | ENVIAR\|ana\|bruno\|2026-10-14T09:12:00.0000000Z\|Bom dia |
| ENVIARARQUIVO | ENVIARARQUIVO\|origem\|destino\|data\|texto\|nome\|base64 | OK\|ENVIARARQUIVO\|mensagem | DESTINATARIO_INEXISTENTE, ARQUIVO_VAZIO, ARQUIVO_MUITO_GRANDE, FALHA_AO_SALVAR_ARQUIVO | ENVIARARQUIVO\|ana\|bruno\|2026-10-14T09:12:00.0000000Z\|Anexo\|oi.txt\|T2k= |
| LISTAR | LISTAR\|apelido[\|contato] | OK\|LISTAR\|histórico | USUARIO_NAO_CONECTADO, DESTINATARIO_INEXISTENTE, PROTOCOLO_INVALIDO | LISTAR\|ana\|bruno |
| SAIR | SAIR\|apelido | OK\|SAIR\|apelido | USUARIO_NAO_CONECTADO, PROTOCOLO_INVALIDO | SAIR\|ana |
| PERFIL | PERFIL\|apelido[\|fotoBase64 ou -] | OK\|PERFIL\|base64 ou - | FOTO_INVALIDA, USUARIO_NAO_CONECTADO | PERFIL\|ana\|- |
| USUARIOS | USUARIOS\|apelido | OK\|USUARIOS\|base64 | USUARIO_NAO_CONECTADO | USUARIOS\|ana |
| ADICIONARCONTATO | ADICIONARCONTATO\|apelido\|contato | OK\|ADICIONARCONTATO\|contato\|estado | DESTINATARIO_INEXISTENTE, NAO_PODE_ADICIONAR_A_SI_MESMO | ADICIONARCONTATO\|ana\|bruno |
| EXCLUIR | EXCLUIR\|apelido\|id | OK\|EXCLUIR\|id\|origem\|destino | MENSAGEM_NAO_ENCONTRADA, SEM_PERMISSAO_PARA_EXCLUIR | EXCLUIR\|ana\|abc123 |
| ENCAMINHAR | ENCAMINHAR\|apelido\|destino\|id | OK\|ENCAMINHAR\|destino | SEM_PERMISSAO_PARA_ENCAMINHAR, DESTINATARIO_INEXISTENTE | ENCAMINHAR\|ana\|bruno\|abc123 |
| NAOLIDAS | NAOLIDAS\|apelido | OK\|NAOLIDAS\|base64 | USUARIO_NAO_CONECTADO | NAOLIDAS\|ana |
| LIDA | LIDA\|apelido\|contato | OK\|LIDA\|contato | USUARIO_NAO_CONECTADO | LIDA\|ana\|bruno |

Os comandos podem retornar ERRO de protocolo, de sessão ou de arquivo quando aplicável. No modo de pasta, o cliente usa um prefixo SESSAO seguido de um identificador da sessão e do comando textual. A resposta é armazenada em uma fila própria da sessão. O modo TCP usa uma linha Base64 por mensagem; em ambos, o protocolo interpretado pelo servidor permanece o mesmo.

## Casos de teste manual

Execute os casos abaixo nos dois canais, além da suíte MSTest. Registre os resultados obtidos durante a execução, sem confundir resultado esperado com resultado verificado.

| Caso | Procedimento | Resultado esperado |
|---|---|---|
| Três usuários | Entrar como ana, bruno e carla | Três sessões e contatos disponíveis |
| Roteamento | Ana envia a Bruno e a Carla | Cada conversa contém somente suas mensagens e avisos pertinentes |
| Destino inexistente | Enviar comando para apelido não cadastrado | ERRO e nenhuma mensagem gravada |
| Offline | Bruno sai, Ana envia mensagem a Bruno e ele entra novamente | Mensagem disponível no histórico |
| Formato inválido | Enviar comando incompleto ou com data inválida | ERRO; servidor permanece em execução |
| Anexo | Enviar arquivo abaixo de 5 MB | Registro no histórico; arquivo acessível pela pasta compartilhada |
| Persistência | Encerrar servidor e clientes e reabrir | Histórico permanece disponível |
| Histórico | Abrir configuração > Histórico em tabela | DataGridView mostra hora, autor e conteúdo |
| Troca de canal | Repetir a conversa escolhendo TCP em vez de pasta compartilhada no login | Mesmos comandos, histórico e interface de aplicação |
| LINQ | Executar servidor com argumento --relatorios prova | Contagem por remetente, busca pelo termo e histórico cronológico |

## Extensão de áudio
`MensagemAudio` herda de `MensagemArquivo` (que herda de `Mensagem`), reutilizando o identificador de arquivo e acrescentando duração. `FormatoAudio` valida o WAV PCM. `GravadorAudio` usa a API multimídia do Windows. O repositório mantém o registro AUDIO; o encaminhamento preserva o tipo.

| Comando | Formato | Sucesso | Erros |
|---|---|---|---|
| ENVIARAUDIO | ENVIARAUDIO\|origem\|destino\|data\|base64 | OK\|ENVIARAUDIO\|mensagem | AUDIO_INVALIDO, DESTINATARIO_INEXISTENTE, REMETENTE_NAO_CONECTADO |
| BAIXARAUDIO | BAIXARAUDIO\|apelido\|id | OK\|BAIXARAUDIO\|base64 | SEM_PERMISSAO_PARA_AUDIO, MENSAGEM_NAO_ENCONTRADA, ARQUIVO_NAO_ENCONTRADO |

## Equivalência com o projeto de referência (Aula 15)

O modelo apresentado na aula é uma referência de comportamento, não uma exigência de nomes ou implementação idêntica. Neste projeto, a comunicação por arquivo usa uma fila de entrada do servidor e respostas separadas por sessão; o TCP é uma segunda implementação do contrato. A consulta do histórico é feita por LISTAR com contato opcional. As mensagens são armazenadas com registros TEXTO, ARQUIVO, SISTEMA e AUDIO, com identificadores quando aplicáveis, em vez de repetir literalmente cada comando recebido. O formato preserva os dados necessários para reconstruir os objetos. A interface organiza conversas em abas de FrmChat, sem depender de um PainelDeConversa derivado de UserControl. A apresentação tem controles e métodos de montagem reutilizados; não foi adotado o UserControl do exemplo. O uso de mensagens de sistema, arquivos e áudio, e as regras de roteamento são cobertos pelo código e pelos testes do projeto. As classes do domínio não dependem de formulários ou de um transporte concreto.
