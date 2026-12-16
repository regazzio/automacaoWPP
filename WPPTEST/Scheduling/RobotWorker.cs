using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using WPPTEST.Reports;

namespace WPPTEST.Scheduling;

public sealed class RobotWorker(
    WorkSchedule schedule,
    ReportCycle cycle,
    TimeProvider time,
    ILogger<RobotWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await RunIfOpenAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Erro crítico no ciclo.");
            }

            var now = time.GetLocalNow().DateTime;
            var next = schedule.NextRun(now);
            var wait = next - now;

            logger.LogInformation("Próxima execução às {Next:dd/MM HH:mm:ss} (em {Wait:hh\\:mm\\:ss}).", next, wait);

            try
            {
                await Task.Delay(wait, time, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task RunIfOpenAsync(CancellationToken ct)
    {
        var now = time.GetLocalNow().DateTime;

        if (schedule.IsOpen(now))
        {
            logger.LogInformation("Horário permitido. Executando... ({Now:HH:mm:ss})", now);
            await cycle.RunAsync(ct);
        }
        else if (schedule.GetWindow(now.DayOfWeek) is null)
        {
            logger.LogInformation("Sem expediente hoje ({Day}).", now.DayOfWeek);
        }
        else
        {
            logger.LogInformation("Fora do horário permitido ({Now:HH:mm}).", now);
        }
    }
}
