using System.Text.Json;

namespace WPPTEST.Services;

public class ProducaoState
{
    public DateOnly Data { get; set; }
    public Dictionary<string, double> Valores { get; set; } = new();
}

public class StateService
{
    private readonly string _caminhoArquivo;

    public StateService(string caminhoArquivo)
    {
        _caminhoArquivo = caminhoArquivo;
    }

    public ProducaoState? LerEstado()
    {
        if (!File.Exists(_caminhoArquivo))
        {
            Console.WriteLine("Nenhum estado anterior encontrado (primeira execução).");
            return null;
        }

        var json = File.ReadAllText(_caminhoArquivo);
        var estado = JsonSerializer.Deserialize<ProducaoState>(json);

        if (estado == null)
            return null;

        var hoje = DateOnly.FromDateTime(DateTime.Now);

        if (estado.Data != hoje)
        {
            Console.WriteLine($"Estado é de outro dia ({estado.Data}). Considerando como zerado.");
            return null;
        }

        return estado;
    }

    public void SalvarEstado(string chave, double valorAtual)
    {
        var estado = LerEstado() ?? new ProducaoState();

        estado.Data = DateOnly.FromDateTime(DateTime.Now);
        estado.Valores[chave] = valorAtual;

        var pasta = Path.GetDirectoryName(_caminhoArquivo);
        if (!string.IsNullOrEmpty(pasta) && !Directory.Exists(pasta))
            Directory.CreateDirectory(pasta);

        var json = JsonSerializer.Serialize(estado, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_caminhoArquivo, json);

        Console.WriteLine($"Estado salvo: [{chave}] {valorAtual} em {estado.Data}");
    }

    public bool HouveMudanca(string chave, double valorAtual)
    {
        var estadoAnterior = LerEstado();

        if (estadoAnterior == null || !estadoAnterior.Valores.TryGetValue(chave, out var valorAnterior))
        {
            Console.WriteLine($"Sem valor anterior para '{chave}' — considerando como mudança.");
            return true;
        }

        bool mudou = valorAnterior != valorAtual;

        Console.WriteLine(mudou
            ? $"[{chave}] Valor mudou: {valorAnterior} → {valorAtual}"
            : $"[{chave}] Valor não mudou (continua {valorAtual}).");

        return mudou;
    }
}