using WPPTEST.Config;
using WPPTEST.Services;
using static WPPTEST.Config.AppConfig;

DotNetEnv.Env.Load();

const int HoraInicioSemana = 9;
const int HoraFimSemana = 20;
const int HoraInicioSabado = 10;
const int HoraFimSabado = 13;

while (true)
{
    try
    {
        var agora = DateTime.Now;
        var (horaInicio, horaFim, diaValido) = ObterJanelaDoDia(agora.DayOfWeek);

        if (diaValido && agora.Hour >= horaInicio && agora.Hour <= horaFim)
        {
            Console.WriteLine($"Horário permitido. Executando... ({agora:HH:mm:ss})");
            await ExecutarAutomacaoAsync();
        }
        else if (!diaValido)
        {
            Console.WriteLine($"Sem expediente hoje ({agora:dddd}).");
        }
        else
        {
            Console.WriteLine($"Fora do horário permitido ({agora:HH:mm}).");
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("ERRO CRÍTICO NO CICLO: " + ex.Message);
        Console.WriteLine(ex.StackTrace);
    }

    var proximaExecucao = ProximoHorarioValido(DateTime.Now);
    var tempoParaEsperar = proximaExecucao - DateTime.Now;

    Console.WriteLine($"Próxima execução às {proximaExecucao:dd/MM HH:mm:ss} (em {tempoParaEsperar:hh\\:mm\\:ss}).");
    await Task.Delay(tempoParaEsperar);
}

static (int horaInicio, int horaFim, bool diaValido) ObterJanelaDoDia(DayOfWeek dia)
{
    return dia switch
    {
        DayOfWeek.Sunday => (0, 0, false),
        DayOfWeek.Saturday => (HoraInicioSabado, HoraFimSabado, true),
        _ => (HoraInicioSemana, HoraFimSemana, true) 
    };
}

static DateTime ProximoHorarioValido(DateTime referencia)
{
    var candidato = referencia.Date.AddHours(referencia.Hour + 1);

    while (true)
    {
        var (horaInicio, horaFim, diaValido) = ObterJanelaDoDia(candidato.DayOfWeek);

        if (!diaValido)
        {
            
            candidato = candidato.Date.AddDays(1).AddHours(HoraInicioSemana);
            continue;
        }

        if (candidato.Hour > horaFim)
        {
            
            candidato = candidato.Date.AddDays(1);
            var (proximaHoraInicio, _, proximoDiaValido) = ObterJanelaDoDia(candidato.DayOfWeek);
            if (!proximoDiaValido)
                continue; 
            candidato = candidato.AddHours(proximaHoraInicio);
            continue;
        }

        if (candidato.Hour < horaInicio)
        {
            candidato = candidato.Date.AddHours(horaInicio);
            continue;
        }

        break; 
    }

    return candidato;
}    

async Task ExecutarAutomacaoAsync()
{
    var excel = new ExcelService();
    var fileImage = new FileImageService();
    var stateService = new StateService(CaminhoEstadoProducao);

    var whatsapp = new WPPTEST.ServicesApi.EvolutionApiClient(
        baseUrl: ServerUrl,
        apiKey: ApiKey,
        instanceName: InstanceName
    );
    

    try
    {
        excel.AbrirExcel();
        excel.AbrirArquivo(CaminhoArquivo);
        excel.ExecutarMacro(NomeMacro);
        Console.WriteLine("Macro finalizada (dados atualizados).");

        var ws = excel.ObterAba("Relatório");

        var (_, ultimaLinhaGeral) = fileImage.ExportarIntervaloComoImagem(ws, "E", 7, "J", CaminhoImagem);

        var valorCelulaGeral = excel.ObterValorCelula(ws, $"F{ultimaLinhaGeral}");

        if (valorCelulaGeral == null)
        {
            Console.WriteLine($"Célula F{ultimaLinhaGeral} vazia — tratando produção geral como 0.");

            await whatsapp.EnviarTextoAsync(
                recipient: GroupId,
                mensagem: "*Produção, não houve alteração*"
            );
        }
        else
        {
            var totalProducaoGeral = valorCelulaGeral.Value;
            Console.WriteLine($"Total de produção geral detectado em F{ultimaLinhaGeral}: {totalProducaoGeral}");

            if (stateService.HouveMudanca("geral", totalProducaoGeral))
            {
                var imagemBase64 = fileImage.ObterImagemComoBase64(CaminhoImagem);

                var agora = DateTime.Now;
                await whatsapp.EnviarAsync(
                    recipient: GroupId,
                    mediaBase64: imagemBase64,
                    caption: $"*Produção até às {agora:HH}*"
                );

                stateService.SalvarEstado("geral", totalProducaoGeral);
                Console.WriteLine("Primeira etapa: mudança detectada, imagem enviada.");
            }
            else
            {
                await whatsapp.EnviarTextoAsync(
                    recipient: GroupId,
                    mensagem: "*Produção, não houve alteração*"
                );
            }
        }

        Console.WriteLine("Primeira etapa concluída com sucesso.");

        excel.ExecutarSegundaMacro(NomeMacroMotos);
        Console.WriteLine("Macro finalizada (dados filtrados).");

        ws = excel.ObterAba("Relatório");

        var (_, ultimaLinhaMotos) = fileImage.ExportarIntervaloComoImagem(ws, "E", 7, "J", CaminhoImagem);

        var valorCelulaMotos = excel.ObterValorCelula(ws, $"F{ultimaLinhaMotos}");

        if (valorCelulaMotos == null)
        {
            Console.WriteLine($"Célula F{ultimaLinhaMotos} vazia — tratando produção motos como 0.");

            await whatsapp.EnviarTextoAsync(
                recipient: GroupId,
                mensagem: "*Produção Motos Concessionária, não houve alteração*"
            );
        }
        else
        {
            var totalProducaoMotos = valorCelulaMotos.Value;
            Console.WriteLine($"Total de produção motos detectado em F{ultimaLinhaMotos}: {totalProducaoMotos}");

            if (stateService.HouveMudanca("motos", totalProducaoMotos))
            {
                var imagemBase64 = fileImage.ObterImagemComoBase64(CaminhoImagem);

                var agora = DateTime.Now;
                await whatsapp.EnviarAsync(
                    recipient: GroupId,
                    mediaBase64: imagemBase64,
                    caption: $"*Produção motos concessionária até às {agora:HH}*"
                );

                stateService.SalvarEstado("motos", totalProducaoMotos);
                Console.WriteLine("Segunda etapa: mudança detectada, imagem enviada.");
            }
            else
            {
                await whatsapp.EnviarTextoAsync(
                    recipient: GroupId,
                    mensagem: "*Produção Motos Concessionária, não houve alteração*"
                );
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine("ERRO: " + ex.Message);
        Console.WriteLine(ex.StackTrace);
    }
    finally
    {
        excel.FecharExcel();

        if (File.Exists(CaminhoImagem))
            File.Delete(CaminhoImagem);
    }
}