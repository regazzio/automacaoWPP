# WPPTEST — Automação de Relatório Excel → WhatsApp

Robô em C# (.NET 8) que, dentro do horário de expediente, atualiza um relatório em Excel, gera uma imagem do trecho da planilha e envia para um grupo do WhatsApp (via Evolution API). Antes de enviar, confere se o total de produção mudou desde a última execução do dia, para nunca mandar a mesma imagem duas vezes.

## Como funciona um ciclo

Toda hora cheia dentro da janela de expediente, o robô abre o Excel uma única vez e passa por cada relatório configurado (hoje: `geral` e `motos`):

1. Roda a macro do relatório.
2. Exporta o intervalo da planilha como imagem e lê o total na coluna de valor, na última linha do intervalo.
3. Decide o que enviar:
   - **Célula vazia** → envia só o texto "não houve alteração" e não grava estado.
   - **Total igual ao último salvo hoje** → envia só o texto "não houve alteração".
   - **Total diferente (ou primeira execução do dia)** → envia a imagem e grava o novo total.
4. Fecha o Excel.

Cada relatório tem o seu próprio valor salvo e falha de forma isolada: se o envio de um falhar, o outro ainda roda, e o estado do que falhou não é gravado (então ele será tentado de novo no próximo ciclo).

## Estrutura

```
WPPTEST/
  Program.cs              monta a aplicação (Generic Host, DI, logs)
  appsettings.json        horários, planilha, relatórios e tentativas de envio
  Configuration/          classes de configuração e validação na subida
  Scheduling/             WorkSchedule (janelas de horário) e RobotWorker (loop)
  Reports/                ReportCycle (regra de negócio) e as interfaces que ele usa
  Infrastructure/
    Excel/                ExcelSession (COM), RangeImageExporter (planilha → PNG)
    Whatsapp/             EvolutionApiClient (com retry)
    State/                JsonStateStore (estado do dia em JSON)
  evolution-server/       docker-compose da Evolution API
WPPTEST.Tests/            testes de horário, estado, ciclo, retry e recorte de imagem
```

`Reports/` não conhece Excel, HTTP nem arquivo: depende só das interfaces em `Ports.cs`, por isso a regra de duplicidade é testada com dublês, sem abrir o Excel.

## Configuração

- **`appsettings.json`**: caminho da planilha, aba, colunas, janelas de horário por dia (dia sem entrada não tem expediente), pasta do estado e a lista de relatórios (macro, legenda com `{hora}` e mensagem de "sem alteração"). Para criar um novo relatório basta adicionar um item em `Robot:Reports`; a `Key` identifica o relatório no arquivo de estado, então não deve ser renomeada depois que o robô já rodou.
- **`.env`** (não versionado), ao lado do executável: `SERVER_URL`, `AUTHENTICATION_API_KEY`, `INSTANCE_NAME` e `GROUP_ID`.
- Se algo estiver faltando ou inválido, o robô não sobe: lista tudo o que falta e sai com código 78.

## Envio ao WhatsApp

Erro 5xx e falha de conexão são repetidos (`Evolution:MaxAttempts`, com `RetryDelaySeconds` entre as tentativas). Erro 4xx e timeout **não** são repetidos, para não arriscar mensagem duplicada.

## Logs e estado

- Logs no console e em `logs/robo-AAAAMMDD.log` (ao lado do executável, 30 dias de histórico).
- O estado fica em `estado_producao.json`, na pasta `Robot:DataDirectory`. Ele é reiniciado automaticamente a cada dia e não é versionado.

## Rodando

```bash
dotnet run --project WPPTEST
dotnet test
```
