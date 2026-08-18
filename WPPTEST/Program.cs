using WPPTEST;
using WPPTEST.Services;
using WPPTEST.Config;
DotNetEnv.Env.Load();  

var excel = new ExcelService();

try
{
    excel.AbrirExcel();
    excel.AbrirArquivo(AppConfig.CaminhoArquivo);
    excel.ExecutarMacro(AppConfig.NomeMacro);

    Console.WriteLine("Tentando exportar intervalo...");
    excel.ExportarIntervaloComoImagem(
        nomeAba: "Relatório",
        colunaReferencia: "E",
        linhaInicial: 7,
        colunaFinal: "J",
        caminhoSaida: AppConfig.CaminhoImagem
    );

    Console.WriteLine("Sucesso! Verifique a imagem em: " + AppConfig.CaminhoImagem);
    Console.ReadLine();
}
catch (Exception ex)
{
    Console.WriteLine("ERRO: " + ex.Message);
    Console.WriteLine(ex.StackTrace);
    Console.ReadLine();
}
finally
{
    excel.FecharExcel();
}