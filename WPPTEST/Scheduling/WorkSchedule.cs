using WPPTEST.Configuration;

namespace WPPTEST.Scheduling;

public sealed class WorkSchedule
{
    private readonly IReadOnlyDictionary<DayOfWeek, WorkWindow> _windows;

    public WorkSchedule(ScheduleOptions options)
    {
        _windows = options.Windows;
    }

    public WorkWindow? GetWindow(DayOfWeek day) =>
        _windows.TryGetValue(day, out var window) ? window : null;

    public bool IsOpen(DateTime moment)
    {
        var window = GetWindow(moment.DayOfWeek);
        return window is not null && moment.Hour >= window.StartHour && moment.Hour <= window.EndHour;
    }

    // Próxima hora cheia, depois de `reference`, que cai dentro de uma janela de expediente.
    public DateTime NextRun(DateTime reference)
    {
        var candidate = reference.Date.AddHours(reference.Hour + 1);

        for (var days = 0; days <= 7; days++)
        {
            var window = GetWindow(candidate.DayOfWeek);

            if (window is not null)
            {
                if (candidate.Hour < window.StartHour)
                    return candidate.Date.AddHours(window.StartHour);

                if (candidate.Hour <= window.EndHour)
                    return candidate;
            }

            candidate = candidate.Date.AddDays(1);
        }

        throw new InvalidOperationException("Nenhum dia da semana tem janela de expediente configurada.");
    }
}
