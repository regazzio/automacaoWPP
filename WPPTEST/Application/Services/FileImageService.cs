using NetOffice.ExcelApi;
using NetOffice.ExcelApi.Enums;
using System.IO;

namespace WPPTEST.Services;

public class FileImageService
{
    public (string caminho, int ultimaLinha) ExportarIntervaloComoImagem(
        Worksheet ws,
        string colunaReferencia,
        int linhaInicial,
        string colunaFinal,
        string caminhoSaida)
    {
        Console.WriteLine("Detectando última linha...");

        var ultimaCelula = ws.Cells[
            ws.Rows.Count,
            colunaReferencia
        ].End(XlDirection.xlUp);

        int ultimaLinha = ultimaCelula.Row;
        

        Console.WriteLine(
            $"Última linha detectada: {ultimaLinha}"
        );

        string enderecoIntervalo =
            $"{colunaReferencia}{linhaInicial}:{colunaFinal}{ultimaLinha}";

        Console.WriteLine(
            $"Intervalo a copiar: {enderecoIntervalo}"
        );

        var intervalo = ws.Range(enderecoIntervalo);

        intervalo.CopyPicture(
            XlPictureAppearance.xlScreen,
            XlCopyPictureFormat.xlBitmap
        );

        Console.WriteLine("CopyPicture executado.");

        double largura = Convert.ToDouble(intervalo.Width);
        double altura = Convert.ToDouble(intervalo.Height);

        var chartObjects = ws.ChartObjects() as ChartObjects;

        if (chartObjects == null)
            throw new InvalidOperationException(
                "Não foi possível criar o ChartObject."
            );

        var chartObj = chartObjects.Add(
            0,
            0,
            largura,
            altura
        );

        Console.WriteLine(
            "ChartObject temporário criado."
        );

        chartObj.Chart.Paste();

        Console.WriteLine(
            "Imagem colada no chart."
        );

        var pasta = Path.GetDirectoryName(caminhoSaida);

        if (!string.IsNullOrEmpty(pasta) &&
            !Directory.Exists(pasta))
        {
            Directory.CreateDirectory(pasta);
        }

        chartObj.Chart.Export(
            caminhoSaida,
            "PNG"
        );

        Console.WriteLine(
            $"Imagem exportada: {caminhoSaida}"
        );

        chartObj.Delete();

        return (caminhoSaida, ultimaLinha);
    }

    public string ObterImagemComoBase64(
        string caminhoImagem)
    {
        if (!File.Exists(caminhoImagem))
            throw new FileNotFoundException(
                "Imagem não encontrada.",
                caminhoImagem
            );

        byte[] imagem = File.ReadAllBytes(
            caminhoImagem
        );

        return Convert.ToBase64String(imagem);
    }
}