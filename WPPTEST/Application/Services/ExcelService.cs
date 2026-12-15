using NetOffice.ExcelApi;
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
            throw new InvalidOperationException(
                "O Excel não foi aberto."
            );

        if (!File.Exists(caminhoArquivo))
            throw new FileNotFoundException(
                "Arquivo não encontrado.",
                caminhoArquivo
            );

        _workbook = _excel.Workbooks.Open(caminhoArquivo);

        Console.WriteLine("Arquivo aberto.");
    }

    public void ExecutarMacro(string nomeMacro)
    {
        if (_excel == null)
            throw new InvalidOperationException(
                "O Excel não foi aberto."
            );

        _excel.Run(nomeMacro);

        Console.WriteLine("Macro executada.");
    }
    public void ExecutarSegundaMacro(string nomeMacroMotos)
    {
        if (_excel == null)
            throw new InvalidOperationException("O Excel não foi aberto.");

        Console.WriteLine($"Executando macro: {nomeMacroMotos}");

        _excel.Run(nomeMacroMotos);

        Console.WriteLine("Segunda macro executada.");
    }

    public Worksheet ObterAba(string nomeAba)
    {
        if (_workbook == null)
            throw new InvalidOperationException(
                "Nenhum arquivo aberto."
            );

        var ws = _workbook.Worksheets[nomeAba] as Worksheet;

        if (ws == null)
            throw new InvalidOperationException(
                $"Aba '{nomeAba}' não encontrada."
            );

        Console.WriteLine($"Aba '{nomeAba}' encontrada.");

        return ws;
    }

    public double? ObterValorCelula(Worksheet ws, string enderecoCelula)
    {
        var celula = ws.Range(enderecoCelula);
        var valor = celula.Value;

        if (valor == null)
        {
            Console.WriteLine($"Célula '{enderecoCelula}' está vazia.");
            return null;
        }

        return Convert.ToDouble(valor);
    }
    

    public void FecharExcel()
    {
        _workbook?.Close(false);

        _excel?.Quit();

        _excel?.Dispose();

        Console.WriteLine("Excel fechado.");
    }
}