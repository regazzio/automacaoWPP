using Microsoft.Extensions.Logging;
using NetOffice.ExcelApi;
using NetOffice.ExcelApi.Enums;
using PDFtoImage;
using SkiaSharp;

namespace WPPTEST.Infrastructure.Excel;

public sealed class RangeImageExporter(ILogger<RangeImageExporter> logger)
{
    // Exporta o intervalo (referenceColumn+startRow até endColumn+última linha) como PNG e devolve a última linha.
    public int Export(Worksheet ws, string referenceColumn, int startRow, string endColumn, string outputPath)
    {
        var lastRow = ws.Cells[ws.Rows.Count, referenceColumn].End(XlDirection.xlUp).Row;
        var range = $"{referenceColumn}{startRow}:{endColumn}{lastRow}";

        logger.LogInformation("Última linha detectada: {LastRow}. Intervalo a copiar: {Range}", lastRow, range);

        var tempPdf = Path.ChangeExtension(outputPath, ".pdf");

        try
        {
            ConfigurePage(ws, range);
            ws.ExportAsFixedFormat(XlFixedFormatType.xlTypePDF, tempPdf, XlFixedFormatQuality.xlQualityStandard, true, false);

            using var original = Conversion.ToImage(File.ReadAllBytes(tempPdf), page: 0, options: new RenderOptions(Dpi: 300));
            using var cropped = TrimWhitespace(original);
            using var file = File.Create(outputPath);
            cropped.Encode(file, SKEncodedImageFormat.Png, 100);
        }
        finally
        {
            ws.PageSetup.PrintArea = "";

            if (File.Exists(tempPdf))
                File.Delete(tempPdf);
        }

        logger.LogInformation("Imagem exportada: {Path}", outputPath);
        return lastRow;
    }

    private static void ConfigurePage(Worksheet ws, string printArea)
    {
        var page = ws.PageSetup;
        page.PrintArea = printArea;
        page.Zoom = false;
        page.FitToPagesWide = 1;
        page.FitToPagesTall = 1;
        page.LeftMargin = 0;
        page.RightMargin = 0;
        page.TopMargin = 0;
        page.BottomMargin = 0;
        page.HeaderMargin = 0;
        page.FooterMargin = 0;
        page.CenterHorizontally = false;
        page.CenterVertically = false;
    }

    internal static SKBitmap TrimWhitespace(SKBitmap original, byte tolerance = 250, int margin = 10)
    {
        var width = original.Width;
        var height = original.Height;
        var pixels = original.Pixels;

        bool IsBlank(SKColor p) => p.Red >= tolerance && p.Green >= tolerance && p.Blue >= tolerance;

        bool RowIsBlank(int y)
        {
            for (var x = 0; x < width; x++)
                if (!IsBlank(pixels[y * width + x])) return false;
            return true;
        }

        bool ColumnIsBlank(int x)
        {
            for (var y = 0; y < height; y++)
                if (!IsBlank(pixels[y * width + x])) return false;
            return true;
        }

        int top = 0, bottom = height - 1, left = 0, right = width - 1;

        while (top < bottom && RowIsBlank(top)) top++;
        while (bottom > top && RowIsBlank(bottom)) bottom--;
        while (left < right && ColumnIsBlank(left)) left++;
        while (right > left && ColumnIsBlank(right)) right--;

        top = Math.Max(0, top - margin);
        left = Math.Max(0, left - margin);
        bottom = Math.Min(height - 1, bottom + margin);
        right = Math.Min(width - 1, right + margin);

        var region = new SKRectI(left, top, right + 1, bottom + 1);

        using var subset = new SKBitmap();
        original.ExtractSubset(subset, region);

        return subset.Copy();
    }
}
