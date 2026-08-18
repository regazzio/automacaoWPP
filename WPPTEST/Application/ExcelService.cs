using NetOffice.ExcelApi;
using NetOffice.ExcelApi.Enums;
using System.IO;
using ExcelApplication = NetOffice.ExcelApi.Application;

namespace WPPTEST.Services;

public class ExcelService
{
    private ExcelApplication? _excel;
    private Workbook? _workbook;

    public void AbrirExcel()
    {
        _excel = new ExcelApplication();
        _excel.Visible = true;
        Console.WriteLine("Excel aberto.");
    }

    public void AbrirArquivo(string caminhoArquivo)
    {
        if (_excel == null)
            throw new InvalidOperationException("O Excel não foi aberto.");

        if (!File.Exists(caminhoArquivo))
            throw new FileNotFoundException("Arquivo não encontrado.", caminhoArquivo);

        _workbook = _excel.Workbooks.Open(caminhoArquivo);
        Console.WriteLine("Arquivo aberto.");
    }

    public void ExecutarMacro(string nomeMacro)
    {
        if (_excel == null)
            throw new InvalidOperationException("O Excel não foi aberto.");

        _excel.Run(nomeMacro);
        Console.WriteLine("Macro executada.");
    }

    public string ExportarIntervaloComoImagem(
        string nomeAba,
        string colunaReferencia,
        int linhaInicial,
        string colunaFinal,
        string caminhoSaida)
    {
        
        if (_workbook == null)
            throw new InvalidOperationException("Nenhum arquivo aberto.");
        foreach (Worksheet sheet in _workbook.Worksheets)
        {
            Console.WriteLine($"Aba encontrada: '{sheet.Name}'");
        }

        var ws = _workbook.Worksheets[nomeAba] as Worksheet;
        if (ws == null)
            throw new InvalidOperationException($"Aba '{nomeAba}' não encontrada.");

        Console.WriteLine($"Aba '{nomeAba}' encontrada.");

        var ultimaCelula = ws.Cells[ws.Rows.Count, colunaReferencia].End(XlDirection.xlUp);
        int ultimaLinha = ultimaCelula.Row;
        Console.WriteLine($"Última linha detectada: {ultimaLinha}");

        string enderecoIntervalo = $"{colunaReferencia}{linhaInicial}:{colunaFinal}{ultimaLinha}";
        Console.WriteLine($"Intervalo a copiar: {enderecoIntervalo}");

        var intervalo = ws.Range(enderecoIntervalo);

        intervalo.CopyPicture(XlPictureAppearance.xlScreen, XlCopyPictureFormat.xlBitmap);
        Console.WriteLine("CopyPicture executado.");

        double largura = Convert.ToDouble(intervalo.Width);
        double altura = Convert.ToDouble(intervalo.Height);

        var chartObjects = ws.ChartObjects() as ChartObjects;
        var chartObj = chartObjects!.Add(0, 0, largura, altura);
        Console.WriteLine("ChartObject temporário criado.");

        chartObj.Chart.Paste();
        Console.WriteLine("Imagem colada no chart.");

        var pasta = Path.GetDirectoryName(caminhoSaida);
        if (!string.IsNullOrEmpty(pasta) && !Directory.Exists(pasta))
            Directory.CreateDirectory(pasta);

        chartObj.Chart.Export(caminhoSaida, "PNG");
        Console.WriteLine($"Imagem exportada: {caminhoSaida}");

        chartObj.Delete();

        return caminhoSaida;
    }

    public void FecharExcel()
    {
        _workbook?.Close(false);
        _excel?.Quit();
        _excel?.Dispose();
        Console.WriteLine("Excel fechado.");
    }
}