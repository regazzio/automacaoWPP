using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NetOffice.ExcelApi;
using WPPTEST.Configuration;
using WPPTEST.Reports;
using ExcelApplication = NetOffice.ExcelApi.Application;

namespace WPPTEST.Infrastructure.Excel;

public sealed class ExcelSessionFactory(
    IOptions<ExcelOptions> options,
    RangeImageExporter exporter,
    ILoggerFactory loggerFactory) : IExcelSessionFactory
{
    public IExcelSession Open()
    {
        var settings = options.Value;

        if (!File.Exists(settings.WorkbookPath))
            throw new FileNotFoundException("Arquivo do relatório não encontrado.", settings.WorkbookPath);

        var logger = loggerFactory.CreateLogger<ExcelSession>();
        var app = new ExcelApplication { Visible = true };

        try
        {
            logger.LogInformation("Excel aberto.");
            var workbook = app.Workbooks.Open(settings.WorkbookPath);
            logger.LogInformation("Arquivo aberto.");

            return new ExcelSession(app, workbook, settings, exporter, logger);
        }
        catch
        {
            ExcelSession.Shutdown(app, workbook: null, logger);
            throw;
        }
    }
}

public sealed class ExcelSession : IExcelSession
{
    private readonly ExcelApplication _app;
    private readonly Workbook _workbook;
    private readonly ExcelOptions _options;
    private readonly RangeImageExporter _exporter;
    private readonly ILogger<ExcelSession> _logger;

    internal ExcelSession(
        ExcelApplication app,
        Workbook workbook,
        ExcelOptions options,
        RangeImageExporter exporter,
        ILogger<ExcelSession> logger)
    {
        _app = app;
        _workbook = workbook;
        _options = options;
        _exporter = exporter;
        _logger = logger;
    }

    public void RunMacro(string macroName)
    {
        _app.Run(macroName);
        _logger.LogInformation("Macro {Macro} finalizada.", macroName);
    }

    public ReportCapture CaptureReport()
    {
        var ws = _workbook.Worksheets[_options.SheetName] as Worksheet
                 ?? throw new InvalidOperationException($"Aba '{_options.SheetName}' não encontrada.");

        var imagePath = Path.Combine(Path.GetTempPath(), $"wpp_{Guid.NewGuid():N}.png");

        try
        {
            var lastRow = _exporter.Export(ws, _options.ReferenceColumn, _options.StartRow, _options.EndColumn, imagePath);
            var png = File.ReadAllBytes(imagePath);
            var total = ReadNumber(ws, $"{_options.ValueColumn}{lastRow}");

            return new ReportCapture(png, lastRow, total);
        }
        finally
        {
            if (File.Exists(imagePath))
                File.Delete(imagePath);
        }
    }

    private static double? ReadNumber(Worksheet ws, string address)
    {
        var value = ws.Range(address).Value;
        return value is null ? null : Convert.ToDouble(value);
    }

    public void Dispose() => Shutdown(_app, _workbook, _logger);

    internal static void Shutdown(ExcelApplication app, Workbook? workbook, ILogger logger)
    {
        try { workbook?.Close(false); }
        catch (Exception ex) { logger.LogWarning(ex, "Falha ao fechar a planilha."); }

        try { app.Quit(); }
        catch (Exception ex) { logger.LogWarning(ex, "Falha ao encerrar o Excel."); }

        try { app.Dispose(); }
        catch (Exception ex) { logger.LogWarning(ex, "Falha ao liberar o Excel."); }

        logger.LogInformation("Excel fechado.");
    }
}
