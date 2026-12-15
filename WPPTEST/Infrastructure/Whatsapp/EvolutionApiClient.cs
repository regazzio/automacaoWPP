using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using WPPTEST.Configuration;
using WPPTEST.Reports;

namespace WPPTEST.Infrastructure.Whatsapp;

public sealed class EvolutionApiClient(
    HttpClient http,
    IOptions<EvolutionOptions> options,
    ILogger<EvolutionApiClient> logger) : IWhatsappSender
{
    private readonly EvolutionOptions _options = options.Value;

    public Task SendImageAsync(byte[] imagePng, string caption, CancellationToken ct = default)
    {
        var body = new
        {
            number = _options.GroupId,
            mediatype = "image",
            mimetype = "image/png",
            caption,
            media = Convert.ToBase64String(imagePng),
            fileName = "relatorioproducao.png"
        };

        return PostAsync($"message/sendMedia/{_options.InstanceName}", body, "Imagem", ct);
    }

    public Task SendTextAsync(string text, CancellationToken ct = default)
    {
        var body = new { number = _options.GroupId, text };

        return PostAsync($"message/sendText/{_options.InstanceName}", body, "Texto", ct);
    }

    // Só repete em erro 5xx ou falha de conexão. Timeout não repete, para não correr o risco de enviar em duplicidade.
    private async Task PostAsync(string path, object body, string kind, CancellationToken ct)
    {
        var json = JsonSerializer.Serialize(body);

        for (var attempt = 1; ; attempt++)
        {
            Exception failure;

            try
            {
                using var content = new StringContent(json, Encoding.UTF8, "application/json");
                using var response = await http.PostAsync(path, content, ct);

                if (response.IsSuccessStatusCode)
                {
                    logger.LogInformation("{Kind} enviado com sucesso via Evolution API.", kind);
                    return;
                }

                var error = await response.Content.ReadAsStringAsync(ct);
                failure = new HttpRequestException(
                    $"Evolution API retornou erro {(int)response.StatusCode}: {error}", null, response.StatusCode);

                if (response.StatusCode < HttpStatusCode.InternalServerError)
                    throw failure;
            }
            catch (HttpRequestException ex) when (ex.StatusCode is null)
            {
                failure = ex;
            }

            if (attempt >= _options.MaxAttempts)
                throw failure;

            logger.LogWarning("{Kind}: tentativa {Attempt}/{Max} falhou ({Error}). Tentando de novo em {Delay}s.",
                kind, attempt, _options.MaxAttempts, failure.Message, _options.RetryDelaySeconds);

            await Task.Delay(TimeSpan.FromSeconds(_options.RetryDelaySeconds), ct);
        }
    }
}
