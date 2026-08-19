using System.Text.Json;

namespace WPPTEST.Services;

public class ProducaoState
{
    public DateOnly Data { get; set; }
    public double UltimoValor { get; set; }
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
    
    public void SalvarEstado(double valorAtual)
    {
        var estado = new ProducaoState
        {
            Data = DateOnly.FromDateTime(DateTime.Now),
            UltimoValor = valorAtual
        };

        var pasta = Path.GetDirectoryName(_caminhoArquivo);
        if (!string.IsNullOrEmpty(pasta) && !Directory.Exists(pasta))
            Directory.CreateDirectory(pasta);

        var json = JsonSerializer.Serialize(estado, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_caminhoArquivo, json);

        Console.WriteLine($"Estado salvo: {valorAtual} em {estado.Data}");
    }
    
    public bool HouveMudanca(double valorAtual)
    {
        var estadoAnterior = LerEstado();

        if (estadoAnterior == null)
        {
            Console.WriteLine("Sem valor anterior para comparar — considerando como mudança.");
            return true;
        }

        bool mudou = estadoAnterior.UltimoValor != valorAtual;

        Console.WriteLine(mudou
            ? $"Valor mudou: {estadoAnterior.UltimoValor} → {valorAtual}"
            : $"Valor não mudou (continua {valorAtual}).");

        return mudou;
    }
}