namespace WPPTEST.Config;

public static class AppConfig
{
    public const string CaminhoArquivo =
        @"C:\Users\vinicius.farias\Documents\Projetos\AUTOMACAO - Boletos Emitidos V11.xlsm";

    public const string NomeMacro = "Planilha2.xang";
    public const string NomeMacroMotos = "Planilha2.Filtrar_Segmentacao_Produto";

    public static readonly string PastaImagem =
        @"C:\Users\vinicius.farias\Documents\Projetos\AutomacaoWPP-main\WPPTEST\Automation\RelatorioImagem";

    public static readonly string CaminhoImagem =
        Path.Combine(PastaImagem, "relatorio.png");
    
    public static readonly string CaminhoEstadoProducao =
        Path.Combine(PastaImagem, "estado_producao.json");

    
    public static readonly string ServerUrl = Environment.GetEnvironmentVariable("SERVER_URL")
                                              ?? throw new InvalidOperationException("SERVER_URL não configurado.");

    public static readonly string ApiKey = Environment.GetEnvironmentVariable("AUTHENTICATION_API_KEY")
                                           ?? throw new InvalidOperationException("AUTHENTICATION_API_KEY não configurado.");

    public static readonly string InstanceName = Environment.GetEnvironmentVariable("INSTANCE_NAME")
                                                 ?? throw new InvalidOperationException("INSTANCE_NAME não configurado.");

    public static readonly string GroupId = Environment.GetEnvironmentVariable("GROUP_ID")
                                            ?? throw new InvalidOperationException("GROUP_ID não configurado.");
}