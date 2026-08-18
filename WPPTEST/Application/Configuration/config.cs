namespace WPPTEST.Config;

public static class AppConfig
{
    public const string CaminhoArquivo =
        @"C:\Users\vinicius.farias\Documents\Projetos\AUTOMACAO - Boletos Emitidos V11.xlsm";

    public const string NomeMacro = "Planilha2.xang";

    public static readonly string PastaImagem =
        @"C:\Users\vinicius.farias\Documents\Projetos\AutomacaoWPP-main\WPPTEST\Automation\RelatorioImagem";

    public static readonly string CaminhoImagem =
        Path.Combine(PastaImagem, "relatorio.png");
}