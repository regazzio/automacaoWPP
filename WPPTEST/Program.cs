using DotNetEnv;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Serilog;
using Serilog.Events;
using WPPTEST.Configuration;
using WPPTEST.Infrastructure.Excel;
using WPPTEST.Infrastructure.State;
using WPPTEST.Infrastructure.Whatsapp;
using WPPTEST.Reports;
using WPPTEST.Scheduling;

const int ExitCodeInvalidConfiguration = 78;

Console.OutputEncoding = System.Text.Encoding.UTF8;

var envFile = Path.Combine(AppContext.BaseDirectory, ".env");
if (File.Exists(envFile))
    Env.Load(envFile);

try
{
    var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
    {
        Args = args,
        ContentRootPath = AppContext.BaseDirectory
    });

    builder.Logging.ClearProviders();
    builder.Services.AddSerilog(logger => logger
        .MinimumLevel.Information()
        .MinimumLevel.Override("Microsoft", LogEventLevel.Warning)
        .WriteTo.Console()
        .WriteTo.File(
            Path.Combine(AppContext.BaseDirectory, "logs", "robo-.log"),
            rollingInterval: RollingInterval.Day,
            retainedFileCountLimit: 30));

    var config = builder.Configuration;

    builder.Services.AddOptions<ExcelOptions>().Bind(config.GetSection(ExcelOptions.SectionName)).ValidateOnStart();
    builder.Services.AddOptions<ScheduleOptions>().Bind(config.GetSection(ScheduleOptions.SectionName)).ValidateOnStart();
    builder.Services.AddOptions<RobotOptions>().Bind(config.GetSection(RobotOptions.SectionName)).ValidateOnStart();
    builder.Services.AddOptions<EvolutionOptions>()
        .Bind(config.GetSection(EvolutionOptions.SectionName))
        .Configure(options =>
        {
            options.ServerUrl = config["SERVER_URL"] ?? "";
            options.ApiKey = config["AUTHENTICATION_API_KEY"] ?? "";
            options.InstanceName = config["INSTANCE_NAME"] ?? "";
            options.GroupId = config["GROUP_ID"] ?? "";
        })
        .ValidateOnStart();

    builder.Services.AddSingleton<IValidateOptions<ExcelOptions>, ExcelOptionsValidator>();
    builder.Services.AddSingleton<IValidateOptions<ScheduleOptions>, ScheduleOptionsValidator>();
    builder.Services.AddSingleton<IValidateOptions<RobotOptions>, RobotOptionsValidator>();
    builder.Services.AddSingleton<IValidateOptions<EvolutionOptions>, EvolutionOptionsValidator>();

    builder.Services.AddSingleton(TimeProvider.System);
    builder.Services.AddSingleton(sp => new WorkSchedule(sp.GetRequiredService<IOptions<ScheduleOptions>>().Value));

    builder.Services.AddSingleton<RangeImageExporter>();
    builder.Services.AddSingleton<IExcelSessionFactory, ExcelSessionFactory>();
    builder.Services.AddSingleton<IStateStore, JsonStateStore>();
    builder.Services.AddHttpClient<IWhatsappSender, EvolutionApiClient>((sp, http) =>
    {
        var evolution = sp.GetRequiredService<IOptions<EvolutionOptions>>().Value;
        http.BaseAddress = new Uri(evolution.ServerUrl.TrimEnd('/') + "/");
        http.DefaultRequestHeaders.Add("apikey", evolution.ApiKey);
        http.Timeout = TimeSpan.FromSeconds(evolution.TimeoutSeconds);
    });

    builder.Services.AddSingleton<ReportCycle>();
    builder.Services.AddHostedService<RobotWorker>();

    using var host = builder.Build();
    await host.RunAsync();
    return 0;
}
catch (OptionsValidationException ex)
{
    Console.Error.WriteLine("Configuração inválida:");
    foreach (var failure in ex.Failures)
        Console.Error.WriteLine($" - {failure}");

    return ExitCodeInvalidConfiguration;
}
finally
{
    await Log.CloseAndFlushAsync();
}
