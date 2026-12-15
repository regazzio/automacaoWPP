namespace WPPTEST.Reports;

// Total é null quando a célula de produção está vazia.
public sealed record ReportCapture(byte[] ImagePng, int LastRow, double? Total);

public interface IExcelSessionFactory
{
    IExcelSession Open();
}

public interface IExcelSession : IDisposable
{
    void RunMacro(string macroName);

    ReportCapture CaptureReport();
}

public interface IWhatsappSender
{
    Task SendImageAsync(byte[] imagePng, string caption, CancellationToken ct = default);

    Task SendTextAsync(string text, CancellationToken ct = default);
}

public interface IStateStore
{
    // Sem valor salvo hoje conta como mudança.
    bool HasChanged(string key, double currentValue);

    void Save(string key, double value);
}
