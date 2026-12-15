using SkiaSharp;
using WPPTEST.Infrastructure.Excel;

namespace WPPTEST.Tests;

public class RangeImageExporterTests
{
    [Fact]
    public void Recorta_o_espaco_em_branco_deixando_a_margem()
    {
        using var bitmap = new SKBitmap(100, 100);
        bitmap.Erase(SKColors.White);

        for (var x = 40; x < 60; x++)
            for (var y = 40; y < 60; y++)
                bitmap.SetPixel(x, y, SKColors.Black);

        using var cropped = RangeImageExporter.TrimWhitespace(bitmap, margin: 10);

        Assert.Equal(40, cropped.Width);
        Assert.Equal(40, cropped.Height);
        Assert.Equal(SKColors.Black, cropped.GetPixel(10, 10));
    }

    [Fact]
    public void Margem_nunca_ultrapassa_a_borda_da_imagem()
    {
        using var bitmap = new SKBitmap(50, 50);
        bitmap.Erase(SKColors.White);
        bitmap.SetPixel(2, 2, SKColors.Black);

        using var cropped = RangeImageExporter.TrimWhitespace(bitmap, margin: 10);

        Assert.Equal(13, cropped.Width);
        Assert.Equal(13, cropped.Height);
    }
}
