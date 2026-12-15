using Microsoft.Extensions.Options;

namespace WPPTEST.Configuration;

public sealed class WorkWindow
{
    // Horas inclusivas: com 9 e 20, o robô roda às 9h, 10h, ..., 20h.
    public int StartHour { get; set; }
    public int EndHour { get; set; }
}

public sealed class ScheduleOptions
{
    public const string SectionName = "Schedule";

    // Dias que não aparecem aqui não têm expediente.
    public Dictionary<DayOfWeek, WorkWindow> Windows { get; set; } = new();
}

internal sealed class ScheduleOptionsValidator : IValidateOptions<ScheduleOptions>
{
    public ValidateOptionsResult Validate(string? name, ScheduleOptions options)
    {
        var errors = new List<string>();

        if (options.Windows.Count == 0)
            errors.Add("Schedule:Windows precisa ter ao menos um dia com expediente.");

        foreach (var (day, window) in options.Windows)
        {
            if (window.StartHour is < 0 or > 23 || window.EndHour is < 0 or > 23)
                errors.Add($"Schedule:Windows:{day} precisa ter horas entre 0 e 23.");
            else if (window.EndHour < window.StartHour)
                errors.Add($"Schedule:Windows:{day} tem EndHour menor que StartHour.");
        }

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
