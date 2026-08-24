using NetOffice.ExcelApi;
using NetOffice.ExcelApi.Enums;
using PDFtoImage;
using SkiaSharp;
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

        var pasta = Path.GetDirectoryName(caminhoSaida);
        if (!string.IsNullOrEmpty(pasta) && !Directory.Exists(pasta))
            Directory.CreateDirectory(pasta);

        string caminhoPdfTemp = Path.Combine(
            string.IsNullOrEmpty(pasta) ? "." : pasta,
            $"temp_{Guid.NewGuid():N}.pdf"
        );

        ws.PageSetup.PrintArea = enderecoIntervalo;
        ws.PageSetup.Zoom = false;
        ws.PageSetup.FitToPagesWide = 1;
        ws.PageSetup.FitToPagesTall = 1;
        ws.PageSetup.LeftMargin = 0;
        ws.PageSetup.RightMargin = 0;
        ws.PageSetup.TopMargin = 0;
        ws.PageSetup.BottomMargin = 0;
        ws.PageSetup.HeaderMargin = 0;
        ws.PageSetup.FooterMargin = 0;
        ws.PageSetup.CenterHorizontally = false;
        ws.PageSetup.CenterVertically = false;

        Console.WriteLine("Exportando intervalo como PDF...");

        ws.ExportAsFixedFormat(
            XlFixedFormatType.xlTypePDF,
            caminhoPdfTemp,
            XlFixedFormatQuality.xlQualityStandard,
            true,
            false
        );

        Console.WriteLine("PDF temporário gerado. Convertendo para PNG...");

        byte[] pdfBytes = File.ReadAllBytes(caminhoPdfTemp);

        using SKBitmap bitmapOriginal = Conversion.ToImage(
            pdfBytes,
            page: 0,
            options: new RenderOptions(Dpi: 300)
        );

        Console.WriteLine("Recortando espaço em branco (auto-crop)...");

        using SKBitmap bitmapRecortado = RecortarEspacoBranco(bitmapOriginal);

        using FileStream fs = File.OpenWrite(caminhoSaida);
        bitmapRecortado.Encode(fs, SKEncodedImageFormat.Png, 100);

        Console.WriteLine($"Imagem exportada: {caminhoSaida}");

        File.Delete(caminhoPdfTemp);

        ws.PageSetup.PrintArea = "";

        return (caminhoSaida, ultimaLinha);
    }

    /// <summary>
    /// Remove as bordas em branco (ou quase brancas) ao redor do conteúdo da imagem,
    /// varrendo linhas/colunas de pixels a partir das bordas até encontrar conteúdo real.
    /// </summary>
    private SKBitmap RecortarEspacoBranco(SKBitmap original, byte tolerancia = 250)
    {
        int largura = original.Width;
        int altura = original.Height;

        int top = 0, bottom = altura - 1, left = 0, right = largura - 1;

        bool LinhaEmBranco(int y)
        {
            for (int x = 0; x < largura; x++)
            {
                var pixel = original.GetPixel(x, y);
                if (pixel.Red < tolerancia || pixel.Green < tolerancia || pixel.Blue < tolerancia)
                    return false;
            }
            return true;
        }

        bool ColunaEmBranco(int x)
        {
            for (int y = 0; y < altura; y++)
            {
                var pixel = original.GetPixel(x, y);
                if (pixel.Red < tolerancia || pixel.Green < tolerancia || pixel.Blue < tolerancia)
                    return false;
            }
            return true;
        }

        while (top < bottom && LinhaEmBranco(top)) top++;
        while (bottom > top && LinhaEmBranco(bottom)) bottom--;
        while (left < right && ColunaEmBranco(left)) left++;
        while (right > left && ColunaEmBranco(right)) right--;

        // Margem de segurança de alguns pixels pra não colar o texto na borda
        int margem = 10;
        top = Math.Max(0, top - margem);
        left = Math.Max(0, left - margem);
        bottom = Math.Min(altura - 1, bottom + margem);
        right = Math.Min(largura - 1, right + margem);

        var regiao = new SKRectI(left, top, right + 1, bottom + 1);
        var recorte = new SKBitmap(regiao.Width, regiao.Height);

        using var canvas = new SKCanvas(recorte);
        canvas.DrawBitmap(
            original,
            regiao,
            new SKRect(0, 0, regiao.Width, regiao.Height)
        );

        return recorte;
    }

    public string ObterImagemComoBase64(string caminhoImagem)
    {
        if (!File.Exists(caminhoImagem))
            throw new FileNotFoundException(
                "Imagem não encontrada.",
                caminhoImagem
            );

        byte[] imagem = File.ReadAllBytes(caminhoImagem);
        return Convert.ToBase64String(imagem);
    }
}