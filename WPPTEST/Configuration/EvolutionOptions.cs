using Microsoft.Extensions.Options;

namespace WPPTEST.Configuration;

public sealed class EvolutionOptions
{
    public const string SectionName = "Evolution";

    // Segredos: vêm do .env (SERVER_URL, AUTHENTICATION_API_KEY, INSTANCE_NAME, GROUP_ID).
    public string ServerUrl { get; set; } = "";
    public string ApiKey { get; set; } = "";
    public string InstanceName { get; set; } = "";
    public string GroupId { get; set; } = "";

    public int MaxAttempts { get; set; } = 3;
    public int RetryDelaySeconds { get; set; } = 10;
    public int TimeoutSeconds { get; set; } = 120;
}

internal sealed class EvolutionOptionsValidator : IValidateOptions<EvolutionOptions>
{
    public ValidateOptionsResult Validate(string? name, EvolutionOptions options)
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(options.ServerUrl)) errors.Add("Variável SERVER_URL não configurada no .env.");
        if (string.IsNullOrWhiteSpace(options.ApiKey)) errors.Add("Variável AUTHENTICATION_API_KEY não configurada no .env.");
        if (string.IsNullOrWhiteSpace(options.InstanceName)) errors.Add("Variável INSTANCE_NAME não configurada no .env.");
        if (string.IsNullOrWhiteSpace(options.GroupId)) errors.Add("Variável GROUP_ID não configurada no .env.");
        if (options.MaxAttempts < 1) errors.Add("Evolution:MaxAttempts deve ser pelo menos 1.");
        if (options.RetryDelaySeconds < 0) errors.Add("Evolution:RetryDelaySeconds não pode ser negativo.");
        if (options.TimeoutSeconds < 1) errors.Add("Evolution:TimeoutSeconds deve ser pelo menos 1.");

        return errors.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(errors);
    }
}
