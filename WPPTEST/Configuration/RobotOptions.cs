using Microsoft.Extensions.Options;

namespace WPPTEST.Configuration;

public sealed class ReportOptions
{
    // Identifica o relatório no arquivo de estado; não pode mudar depois que o robô já rodou.
    public string Key { get; set; } = "";

    public string? Macro { get; set; }

    // "{hora}" vira a hora cheia (HH) do envio.
    public string Caption { get; set; } = "";
    public string UnchangedMessage { get; set; } = "";
}

public sealed class RobotOptions
{
    public const string SectionName = "Robot";

    public string DataDirectory { get; set; } = "";
    public List<ReportOptions> Reports { get; set; } = new();
}

internal sealed class RobotOptionsValidator : IValidateOptions<RobotOptions>
{
    public ValidateOptionsResult Validate(string? name, RobotOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.DataDirectory))
            errors.Add("Robot:DataDirectory não configurado.");

        if (options.Reports.Count == 0)
            errors.Add("Robot:Reports precisa ter ao menos um relatório.");

        foreach (var report in options.Reports)
        {
            if (string.IsNullOrWhiteSpace(report.Key)) errors.Add("Robot:Reports tem um item sem Key.");
            if (string.IsNullOrWhiteSpace(report.Caption)) errors.Add($"Robot:Reports:{report.Key} sem Caption.");
            if (string.IsNullOrWhiteSpace(report.UnchangedMessage)) errors.Add($"Robot:Reports:{report.Key} sem UnchangedMessage.");
        }

        var repeated = options.Reports.GroupBy(r => r.Key).Where(g => g.Count() > 1).Select(g => g.Key);
        foreach (var key in repeated)
            errors.Add($"Robot:Reports tem a Key '{key}' repetida.");

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
