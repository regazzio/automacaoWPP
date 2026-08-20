using System.Text;
using System.Text.Json;

namespace WPPTEST.ServicesApi;

public class EvolutionApiClient
{
    private readonly string _baseUrl;
    private readonly string _instance;
    private readonly HttpClient _http;

    public EvolutionApiClient(string baseUrl, string apiKey, string instanceName)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _instance = instanceName;

        _http = new HttpClient();
        _http.DefaultRequestHeaders.Add("apikey", apiKey);
    }

    public async Task EnviarAsync(
        string recipient,
        string mediaBase64,
        string caption,
        string mimetype = "image/png",
        string filename = "relatorioproducao.png")
    {
        var url = $"{_baseUrl}/message/sendMedia/{_instance}";

        var body = new
        {
            number = recipient,
            mediatype = "image",
            mimetype,
            caption,
            media = mediaBase64,
            fileName = filename
        };

        var json = JsonSerializer.Serialize(body);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var resp = await _http.PostAsync(url, content);

        if (!resp.IsSuccessStatusCode)
        {
            var erro = await resp.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"Evolution API retornou erro {(int)resp.StatusCode}: {erro}");
        }

        Console.WriteLine("Imagem enviada com sucesso via Evolution API.");
    }

    public async Task EnviarTextoAsync(string recipient, string mensagem)
    {
        var url = $"{_baseUrl}/message/sendText/{_instance}";
        var body = new
        {
            number = recipient,
            text = mensagem
        };
        var json = JsonSerializer.Serialize(body);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        
        var resp = await _http.PostAsync(url, content);

        if (!resp.IsSuccessStatusCode)
        {
            var erro = await resp.Content.ReadAsStringAsync();
            throw new HttpRequestException($"Evolution API retornou erro: " + erro);
        }
        Console.WriteLine("Texto enviado de motos enviado com sucesso via Evolution API.");
    }
}