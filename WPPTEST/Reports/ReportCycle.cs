using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WPPTEST.Configuration;

namespace WPPTEST.Reports;

public sealed class ReportCycle(
    IExcelSessionFactory excelFactory,
    IWhatsappSender whatsapp,
    IStateStore state,
    IOptions<RobotOptions> options,
    TimeProvider time,
    ILogger<ReportCycle> logger)
{
    public async Task RunAsync(CancellationToken ct)
    {
        using var excel = excelFactory.Open();

        foreach (var report in options.Value.Reports)
        {
            ct.ThrowIfCancellationRequested();

            try
            {
                await RunReportAsync(excel, report, ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Falha na etapa '{Report}'. Seguindo para a próxima.", report.Key);
            }
        }
    }

    private async Task RunReportAsync(IExcelSession excel, ReportOptions report, CancellationToken ct)
    {
        if (!string.IsNullOrWhiteSpace(report.Macro))
        {
            logger.LogInformation("Executando macro {Macro}...", report.Macro);
            excel.RunMacro(report.Macro);
        }

        var capture = excel.CaptureReport();

        if (capture.Total is not { } total)
        {
            logger.LogWarning("Etapa '{Report}': célula de produção da linha {Row} vazia. Tratando como sem alteração.",
                report.Key, capture.LastRow);
            await whatsapp.SendTextAsync(report.UnchangedMessage, ct);
            return;
        }

        logger.LogInformation("Etapa '{Report}': total {Total} na linha {Row}.", report.Key, total, capture.LastRow);

        if (!state.HasChanged(report.Key, total))
        {
            await whatsapp.SendTextAsync(report.UnchangedMessage, ct);
            return;
        }

        var hour = time.GetLocalNow().ToString("HH");
        await whatsapp.SendImageAsync(capture.ImagePng, report.Caption.Replace("{hora}", hour), ct);

        state.Save(report.Key, total);
        logger.LogInformation("Etapa '{Report}': mudança detectada, imagem enviada.", report.Key);
    }
}
