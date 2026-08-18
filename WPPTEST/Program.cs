using WPPTEST.Config;
using WPPTEST.Services;
using static WPPTEST.Config.AppConfig;

DotNetEnv.Env.Load();

var excel = new ExcelService();
var fileImage = new FileImageService();

var whatsapp = new EvolutionApiClient(
    baseUrl: ServerUrl,
    apiKey: ApiKey,
    instanceName: InstanceName
);

try
{
    excel.AbrirExcel();

    excel.AbrirArquivo(CaminhoArquivo);

    excel.ExecutarMacro(NomeMacro);

    Console.WriteLine("Macro finalizada (dados atualizados).");

    Console.WriteLine("Exportando intervalo como imagem...");

    var ws = excel.ObterAba("Relatório");

    fileImage.ExportarIntervaloComoImagem(
        ws,
        "E",
        7,
        "J",
        CaminhoImagem
    );
    

    Console.WriteLine("Lendo imagem exportada...");
    
    

    var imagemBase64 = fileImage.ObterImagemComoBase64(
        CaminhoImagem
    );

    Console.WriteLine("Enviando para o WhatsApp...");

    var agora = DateTime.Now;

    await whatsapp.EnviarAsync(
        recipient: GroupId,
        mediaBase64: imagemBase64,
        caption: $"*Relatório atualizado - {agora:dd/MM} às {agora:HH:mm}*"
    );

    Console.WriteLine("Primeira etapa concluída com sucesso.");
    
    excel.ExecutarSegundaMacro(NomeMacroMotos);
    
    Console.WriteLine("Macro finalizada (dados filtrados).");
    
    Console.WriteLine("Exportando intervalo como imagem...");

     ws = excel.ObterAba("Relatório");

    fileImage.ExportarIntervaloComoImagem(
        ws,
        "E",
        7,
        "J",
        CaminhoImagem
    );
    

    Console.WriteLine("Lendo imagem exportada...");
    
     imagemBase64 = fileImage.ObterImagemComoBase64(
        CaminhoImagem
    );

    Console.WriteLine("Enviando para o WhatsApp...");

     agora = DateTime.Now;

    await whatsapp.EnviarAsync(
        recipient: GroupId,
        mediaBase64: imagemBase64,
        caption: $"*Relatório atualizado - {agora:dd/MM} às {agora:HH:mm}*"
    );
}
catch (Exception ex)
{
    Console.WriteLine("ERRO: " + ex.Message);
    Console.WriteLine(ex.StackTrace);
}
finally
{
    excel.FecharExcel();

    if (File.Exists(CaminhoImagem))
        File.Delete(CaminhoImagem);
}

Console.ReadLine();