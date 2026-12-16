using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WPPTEST.Configuration;
using WPPTEST.Infrastructure.State;

namespace WPPTEST.Tests;

public class JsonStateStoreTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "wpptest_" + Guid.NewGuid().ToString("N"));
    private readonly TestTimeProvider _time = new(DateTime.Parse("2026-09-18 10:00"));

    private string StateFile => Path.Combine(_dir, "estado_producao.json");

    private JsonStateStore CreateStore() =>
        new(Options.Create(new RobotOptions { DataDirectory = _dir }), _time, NullLogger<JsonStateStore>.Instance);

    public void Dispose()
    {
        if (Directory.Exists(_dir))
            Directory.Delete(_dir, recursive: true);
    }

    [Fact]
    public void Sem_arquivo_conta_como_mudanca()
    {
        Assert.True(CreateStore().HasChanged("geral", 10));
    }

    [Fact]
    public void Mesmo_valor_salvo_nao_conta_como_mudanca()
    {
        var store = CreateStore();
        store.Save("geral", 10);

        Assert.False(store.HasChanged("geral", 10));
    }

    [Fact]
    public void Valor_diferente_conta_como_mudanca()
    {
        var store = CreateStore();
        store.Save("geral", 10);

        Assert.True(store.HasChanged("geral", 11));
    }

    [Fact]
    public void Chaves_sao_independentes_e_salvar_uma_nao_apaga_a_outra()
    {
        var store = CreateStore();
        store.Save("geral", 100);
        store.Save("motos", 8);

        Assert.False(store.HasChanged("geral", 100));
        Assert.False(store.HasChanged("motos", 8));
        Assert.True(store.HasChanged("motos", 100));
    }

    [Fact]
    public void Estado_de_outro_dia_e_ignorado()
    {
        var store = CreateStore();
        store.Save("geral", 10);

        _time.Now = DateTime.Parse("2026-09-19 10:00");

        Assert.True(store.HasChanged("geral", 10));
    }

    [Fact]
    public void Arquivo_corrompido_nao_derruba_e_conta_como_mudanca()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(StateFile, "{ isso nao e json");

        Assert.True(CreateStore().HasChanged("geral", 10));
    }

    [Fact]
    public void Formato_antigo_do_arquivo_conta_como_sem_valor()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(StateFile, """{ "Data": "2026-09-18", "UltimoValor": 10 }""");

        Assert.True(CreateStore().HasChanged("motos", 10));
    }

    [Fact]
    public void Salvar_sobre_arquivo_do_formato_antigo_funciona()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(StateFile, """{ "Data": "2026-09-18", "UltimoValor": 10 }""");

        var store = CreateStore();
        store.Save("motos", 10);

        Assert.False(store.HasChanged("motos", 10));
    }
}
