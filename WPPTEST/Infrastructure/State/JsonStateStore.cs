using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WPPTEST.Configuration;
using WPPTEST.Reports;

namespace WPPTEST.Infrastructure.State;

public sealed class ProducaoState
{
    public DateOnly Data { get; set; }
    public Dictionary<string, double> Valores { get; set; } = new();
}

public sealed class JsonStateStore(
    IOptions<RobotOptions> options,
    TimeProvider time,
    ILogger<JsonStateStore> logger) : IStateStore
{
    private static readonly JsonSerializerOptions WriteOptions = new() { WriteIndented = true };

    private readonly string _path = Path.Combine(options.Value.DataDirectory, "estado_producao.json");

    public bool HasChanged(string key, double currentValue)
    {
        var state = LoadToday();

        if (state is null || !state.Valores.TryGetValue(key, out var previous))
        {
            logger.LogInformation("[{Key}] Sem valor anterior para comparar. Considerando como mudança.", key);
            return true;
        }

        var changed = previous != currentValue;

        if (changed)
            logger.LogInformation("[{Key}] Valor mudou: {Previous} → {Current}", key, previous, currentValue);
        else
            logger.LogInformation("[{Key}] Valor não mudou (continua {Current}).", key, currentValue);

        return changed;
    }

    public void Save(string key, double value)
    {
        var state = LoadToday() ?? new ProducaoState();
        state.Data = Today();
        state.Valores[key] = value;

        Directory.CreateDirectory(options.Value.DataDirectory);

        var temp = _path + ".tmp";
        File.WriteAllText(temp, JsonSerializer.Serialize(state, WriteOptions));
        File.Move(temp, _path, overwrite: true);

        logger.LogInformation("Estado salvo: [{Key}] {Value} em {Date}", key, value, state.Data);
    }

    private DateOnly Today() => DateOnly.FromDateTime(time.GetLocalNow().DateTime);

    private ProducaoState? LoadToday()
    {
        if (!File.Exists(_path))
        {
            logger.LogInformation("Nenhum estado anterior encontrado.");
            return null;
        }

        ProducaoState? state;

        try
        {
            state = JsonSerializer.Deserialize<ProducaoState>(File.ReadAllText(_path));
        }
        catch (JsonException ex)
        {
            logger.LogWarning(ex, "Arquivo de estado ilegível. Considerando como zerado.");
            return null;
        }

        if (state is null)
            return null;

        if (state.Data != Today())
        {
            logger.LogInformation("Estado é de outro dia ({Date}). Considerando como zerado.", state.Data);
            return null;
        }

        return state;
    }
}
