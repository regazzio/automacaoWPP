using System.Drawing;
using System.Drawing.Imaging;
using NetOffice.ExcelApi;
using NetOffice.ExcelApi.Enums;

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

        var ultimaCelula = ws.Cells[ws.Rows.Count, colunaReferencia].End(XlDirection.xlUp);
        int ultimaLinha = ultimaCelula.Row;

        Console.WriteLine($"Última linha detectada: {ultimaLinha}");

        int colunaInicial = ColunaParaIndice(colunaReferencia);
        int colunaFinalIdx = ColunaParaIndice(colunaFinal);

        int totalColunas = colunaFinalIdx - colunaInicial + 1;
        int totalLinhas = ultimaLinha - linhaInicial + 1;

        const int larguraCelula = 100;
        const int alturaCelula = 22;
        int larguraImagem = totalColunas * larguraCelula;
        int alturaImagem = totalLinhas * alturaCelula;

        using var bitmap = new Bitmap(larguraImagem, alturaImagem);
        using var g = Graphics.FromImage(bitmap);
        g.Clear(Color.White);

        using var fonte = new System.Drawing.Font("Calibri", 10);
        using var pincelTexto = new SolidBrush(Color.Black);
        using var caneta = new Pen(Color.LightGray);

        for (int linha = 0; linha < totalLinhas; linha++)
        {
            for (int coluna = 0; coluna < totalColunas; coluna++)
            {
                int linhaExcel = linhaInicial + linha;
                int colunaExcel = colunaInicial + coluna;

                var celula = (NetOffice.ExcelApi.Range)ws.Cells[linhaExcel, colunaExcel];
                var valor = celula.Value?.ToString() ?? "";

                int x = coluna * larguraCelula;
                int y = linha * alturaCelula;
                var retangulo = new System.Drawing.Rectangle(x, y, larguraCelula, alturaCelula);

               
                var corFundo = ObterCorFundo(celula);
                if (corFundo.HasValue)
                {
                    using var pincelFundo = new SolidBrush(corFundo.Value);
                    g.FillRectangle(pincelFundo, retangulo);
                }

                g.DrawRectangle(caneta, retangulo);

                var formatoTexto = new StringFormat
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };

                g.DrawString(valor, fonte, pincelTexto, retangulo, formatoTexto);
            }
        }

        var pasta = Path.GetDirectoryName(caminhoSaida);
        if (!string.IsNullOrEmpty(pasta) && !Directory.Exists(pasta))
            Directory.CreateDirectory(pasta);

        bitmap.Save(caminhoSaida, ImageFormat.Png);

        Console.WriteLine($"Imagem exportada (modo offline): {caminhoSaida}");

        return (caminhoSaida, ultimaLinha);
    }

    private static Color? ObterCorFundo(NetOffice.ExcelApi.Range celula)
    {
        try
        {
            var interior = celula.Interior;
            var colorObj = interior.Color;

            if (colorObj == null) return null;

            long colorLong = Convert.ToInt64(colorObj);
            if (colorLong == 0xFFFFFF || colorLong < 0) return null; // branco/sem preenchimento

            int r = (int)(colorLong & 0xFF);
            int gVal = (int)((colorLong >> 8) & 0xFF);
            int b = (int)((colorLong >> 16) & 0xFF);

            return Color.FromArgb(r, gVal, b);
        }
        catch
        {
            return null;
        }
    }

    private static int ColunaParaIndice(string coluna)
    {
        int indice = 0;
        foreach (char c in coluna.ToUpper())
        {
            indice = indice * 26 + (c - 'A' + 1);
        }
        return indice;
    }

    public string ObterImagemComoBase64(string caminhoImagem)
    {
        if (!File.Exists(caminhoImagem))
            throw new FileNotFoundException("Imagem não encontrada.", caminhoImagem);

        byte[] imagem = File.ReadAllBytes(caminhoImagem);
        return Convert.ToBase64String(imagem);
    }
}