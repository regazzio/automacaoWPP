 # WPPTEST — Automação de Relatório Excel → WhatsApp

Automação em C# (.NET) que atualiza um relatório em Excel, gera imagens de trechos específicos da planilha e envia essas imagens automaticamente para um grupo do WhatsApp.

## O que o projeto faz

1. Abre o Excel e o arquivo de relatório (`.xlsm`).
2. Executa uma macro que atualiza todos os dados do relatório.
3. Identifica a última linha preenchida da planilha e exporta o intervalo correspondente como imagem.
4. Envia essa imagem para um grupo do WhatsApp.
5. Executa uma segunda macro, que filtra os dados por um segmento específico (Motos Concessionárias).
6. Lê o total de produção resultante desse filtro.
7. Compara esse total com o valor da última execução do dia — se não mudou, não envia mensagem repetida.
8. Se o total mudou, exporta a nova imagem filtrada e envia para o WhatsApp.
9. Fecha o Excel e aguarda um intervalo de tempo antes de repetir o ciclo automaticamente.

## Como funciona por dentro

O projeto é dividido em serviços, cada um com uma responsabilidade:

- **ExcelService** — controla o Excel via automação COM: abre o programa, abre o arquivo, executa as macros e lê valores de células específicas.
- **FileImageService** — copia um intervalo de células da planilha e exporta como arquivo de imagem (PNG).
- **EvolutionApiClient** — envia a imagem para o WhatsApp, através de uma API que faz a ponte entre o programa e o WhatsApp.
- **ProducaoStateService** — guarda o último valor de produção registrado em um arquivo local, permitindo comparar com o valor atual e evitar envios desnecessários. Esse valor é resetado automaticamente a cada novo dia.

O `Program.cs` é o ponto de entrada: ele conecta esses serviços na ordem certa, dentro de um loop que se repete indefinidamente em intervalos definidos.

## Configuração

As informações sensíveis (endereço do servidor, chave de acesso, nome da instância e grupo de destino) ficam em um arquivo `.env`, que não é versionado no repositório. Caminhos de arquivo e nomes de macro ficam centralizados em `AppConfig.cs`.
