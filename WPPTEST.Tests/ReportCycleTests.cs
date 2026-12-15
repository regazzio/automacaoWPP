using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WPPTEST.Configuration;
using WPPTEST.Reports;

namespace WPPTEST.Tests;

public class ReportCycleTests
{
    private static readonly byte[] Png = [1, 2, 3];

    private readonly FakeExcelFactory _excel = new();
    private readonly FakeWhatsapp _whatsapp = new();
    private readonly FakeState _state = new();
    private readonly TestTimeProvider _time = new(DateTime.Parse("2026-09-18 14:20"));

    private ReportCycle CreateCycle() => new(
        _excel,
        _whatsapp,
        _state,
        Options.Create(new RobotOptions
        {
            Reports =
            {
                new ReportOptions { Key = "geral", Macro = "MacroGeral", Caption = "Geral {hora}h", UnchangedMessage = "geral igual" },
                new ReportOptions { Key = "motos", Macro = "MacroMotos", Caption = "Motos {hora}h", UnchangedMessage = "motos igual" },
            }
        }),
        _time,
        NullLogger<ReportCycle>.Instance);

    private static ReportCapture Capture(double? total) => new(Png, 20, total);

    [Fact]
    public async Task Primeira_execucao_envia_imagem_com_a_hora_e_salva_o_estado_das_duas_etapas()
    {
        _excel.Captures.Enqueue(Capture(100));
        _excel.Captures.Enqueue(Capture(8));

        await CreateCycle().RunAsync(default);

        Assert.Equal(["image:Geral 14h", "image:Motos 14h"], _whatsapp.Sent);
        Assert.Equal(100, _state.Values["geral"]);
        Assert.Equal(8, _state.Values["motos"]);
    }

    [Fact]
    public async Task Valor_igual_ao_salvo_envia_so_o_texto_e_nao_regrava_o_estado()
    {
        _state.Values["geral"] = 100;
        _state.Values["motos"] = 8;
        _excel.Captures.Enqueue(Capture(100));
        _excel.Captures.Enqueue(Capture(8));

        await CreateCycle().RunAsync(default);

        Assert.Equal(["text:geral igual", "text:motos igual"], _whatsapp.Sent);
        Assert.Equal(0, _state.SaveCount);
    }

    [Fact]
    public async Task Cada_etapa_compara_so_com_o_seu_proprio_valor()
    {
        _state.Values["geral"] = 100;
        _state.Values["motos"] = 8;
        _excel.Captures.Enqueue(Capture(100));
        _excel.Captures.Enqueue(Capture(9));

        await CreateCycle().RunAsync(default);

        Assert.Equal(["text:geral igual", "image:Motos 14h"], _whatsapp.Sent);
        Assert.Equal(9, _state.Values["motos"]);
        Assert.Equal(100, _state.Values["geral"]);
    }

    [Fact]
    public async Task Celula_vazia_envia_sem_alteracao_nao_salva_estado_e_nao_impede_a_proxima_etapa()
    {
        _state.Values["geral"] = 100;
        _excel.Captures.Enqueue(Capture(null));
        _excel.Captures.Enqueue(Capture(8));

        await CreateCycle().RunAsync(default);

        Assert.Equal(["text:geral igual", "image:Motos 14h"], _whatsapp.Sent);
        Assert.Equal(100, _state.Values["geral"]);
    }

    [Fact]
    public async Task Falha_no_envio_da_primeira_etapa_nao_salva_o_estado_dela_e_a_segunda_ainda_roda()
    {
        _whatsapp.FailOn = "image:Geral 14h";
        _excel.Captures.Enqueue(Capture(100));
        _excel.Captures.Enqueue(Capture(8));

        await CreateCycle().RunAsync(default);

        Assert.False(_state.Values.ContainsKey("geral"));
        Assert.Equal(8, _state.Values["motos"]);
        Assert.Equal(["image:Motos 14h"], _whatsapp.Sent);
    }

    [Fact]
    public async Task Roda_as_macros_na_ordem_e_fecha_o_excel_no_fim()
    {
        _excel.Captures.Enqueue(Capture(100));
        _excel.Captures.Enqueue(Capture(8));

        await CreateCycle().RunAsync(default);

        Assert.Equal(["MacroGeral", "MacroMotos"], _excel.Session.Macros);
        Assert.True(_excel.Session.Disposed);
    }

    [Fact]
    public async Task Excel_e_fechado_mesmo_quando_uma_etapa_falha()
    {
        _excel.Session.FailOnCapture = true;

        await CreateCycle().RunAsync(default);

        Assert.True(_excel.Session.Disposed);
        Assert.Empty(_whatsapp.Sent);
    }

    [Fact]
    public async Task Cancelamento_interrompe_o_ciclo()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => CreateCycle().RunAsync(cts.Token));
        Assert.True(_excel.Session.Disposed);
    }

    private sealed class FakeExcelFactory : IExcelSessionFactory
    {
        public Queue<ReportCapture> Captures { get; } = new();
        public FakeExcelSession Session { get; }

        public FakeExcelFactory() => Session = new FakeExcelSession(Captures);

        public IExcelSession Open() => Session;
    }

    private sealed class FakeExcelSession(Queue<ReportCapture> captures) : IExcelSession
    {
        public List<string> Macros { get; } = [];
        public bool Disposed { get; private set; }
        public bool FailOnCapture { get; set; }

        public void RunMacro(string macroName) => Macros.Add(macroName);

        public ReportCapture CaptureReport() =>
            FailOnCapture ? throw new InvalidOperationException("falha no excel") : captures.Dequeue();

        public void Dispose() => Disposed = true;
    }

    private sealed class FakeWhatsapp : IWhatsappSender
    {
        public List<string> Sent { get; } = [];
        public string? FailOn { get; set; }

        public Task SendImageAsync(byte[] imagePng, string caption, CancellationToken ct = default) =>
            Record($"image:{caption}");

        public Task SendTextAsync(string text, CancellationToken ct = default) =>
            Record($"text:{text}");

        private Task Record(string message)
        {
            if (message == FailOn)
                throw new HttpRequestException("Evolution API retornou erro 500");

            Sent.Add(message);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeState : IStateStore
    {
        public Dictionary<string, double> Values { get; } = new();
        public int SaveCount { get; private set; }

        public bool HasChanged(string key, double currentValue) =>
            !Values.TryGetValue(key, out var previous) || previous != currentValue;

        public void Save(string key, double value)
        {
            Values[key] = value;
            SaveCount++;
        }
    }
}
