using WPPTEST.Config;
using WPPTEST.Services;
using static WPPTEST.Config.AppConfig;

DotNetEnv.Env.Load();

while (true)
{
    if (DateTime.Now.Hour <= 20 && DateTime.Now.Hour >= 9 )
    {   
        Console.WriteLine("Horário permitido.");

        ExecutarAutomacaoAsync();

        Console.WriteLine($"Executando daqui uma hora... ({DateTime.Now:HH:mm:ss})");
        await Task.Delay(TimeSpan.FromHours(1));
    }
    else
    {
        Console.WriteLine("Horário incorreto.");
    }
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

        var (_, _) = fileImage.ExportarIntervaloComoImagem(ws, "E", 7, "J", CaminhoImagem);

        var imagemBase64 = fileImage.ObterImagemComoBase64(CaminhoImagem);

        var agora = DateTime.Now;
        await whatsapp.EnviarAsync(
            recipient: GroupId,
            mediaBase64: imagemBase64,
            caption: $"*Produção até às {agora:HH}*"
        );

        Console.WriteLine("Primeira etapa concluída com sucesso.");

        excel.ExecutarSegundaMacro(NomeMacroMotos);
        Console.WriteLine("Macro finalizada (dados filtrados).");

        ws = excel.ObterAba("Relatório");

        var (_, ultimaLinha) = fileImage.ExportarIntervaloComoImagem(ws, "E", 7, "J", CaminhoImagem);

        var totalProducao = excel.ObterValorCelula(ws, $"F{ultimaLinha}");
        Console.WriteLine($"Total de produção detectado em F{ultimaLinha}: {totalProducao}");

        if (stateService.HouveMudanca(totalProducao))
        {
            imagemBase64 = fileImage.ObterImagemComoBase64(CaminhoImagem);

            agora = DateTime.Now;
            await whatsapp.EnviarAsync(
                recipient: GroupId,
                mediaBase64: imagemBase64,
                caption: $"*Produção motos concessionária até às {agora:HH}*"
            );

            stateService.SalvarEstado(totalProducao);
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