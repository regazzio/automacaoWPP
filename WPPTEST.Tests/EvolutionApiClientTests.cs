using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WPPTEST.Configuration;
using WPPTEST.Infrastructure.Whatsapp;

namespace WPPTEST.Tests;

public class EvolutionApiClientTests
{
    private static EvolutionApiClient CreateClient(StubHandler handler, int maxAttempts = 3) =>
        new(
            new HttpClient(handler) { BaseAddress = new Uri("http://evolution.test/") },
            Options.Create(new EvolutionOptions
            {
                InstanceName = "inst",
                GroupId = "grupo",
                MaxAttempts = maxAttempts,
                RetryDelaySeconds = 0
            }),
            NullLogger<EvolutionApiClient>.Instance);

    [Fact]
    public async Task Envia_texto_para_a_instancia_e_o_grupo_configurados()
    {
        var handler = new StubHandler(HttpStatusCode.Created);

        await CreateClient(handler).SendTextAsync("oi");

        var request = Assert.Single(handler.Requests);
        Assert.Equal("http://evolution.test/message/sendText/inst", request.Url);
        Assert.Contains("\"number\":\"grupo\"", request.Body);
        Assert.Contains("\"text\":\"oi\"", request.Body);
    }

    [Fact]
    public async Task Envia_imagem_em_base64_com_a_legenda()
    {
        var handler = new StubHandler(HttpStatusCode.Created);

        await CreateClient(handler).SendImageAsync([1, 2, 3], "legenda");

        var request = Assert.Single(handler.Requests);
        Assert.Equal("http://evolution.test/message/sendMedia/inst", request.Url);
        Assert.Contains("\"caption\":\"legenda\"", request.Body);
        Assert.Contains($"\"media\":\"{Convert.ToBase64String([1, 2, 3])}\"", request.Body);
    }

    [Fact]
    public async Task Erro_500_e_repetido_ate_dar_certo()
    {
        var handler = new StubHandler(HttpStatusCode.InternalServerError, HttpStatusCode.InternalServerError, HttpStatusCode.Created);

        await CreateClient(handler).SendTextAsync("oi");

        Assert.Equal(3, handler.Requests.Count);
    }

    [Fact]
    public async Task Erro_500_continuo_falha_depois_do_maximo_de_tentativas()
    {
        var handler = new StubHandler(HttpStatusCode.InternalServerError);

        var error = await Assert.ThrowsAsync<HttpRequestException>(() => CreateClient(handler, maxAttempts: 2).SendTextAsync("oi"));

        Assert.Equal(HttpStatusCode.InternalServerError, error.StatusCode);
        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task Erro_4xx_nao_e_repetido()
    {
        var handler = new StubHandler(HttpStatusCode.BadRequest);

        await Assert.ThrowsAsync<HttpRequestException>(() => CreateClient(handler).SendTextAsync("oi"));

        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task Falha_de_conexao_e_repetida()
    {
        var handler = new StubHandler(new HttpRequestException("conexão recusada"), HttpStatusCode.Created);

        await CreateClient(handler).SendTextAsync("oi");

        Assert.Equal(2, handler.Requests.Count);
    }

    [Fact]
    public async Task Timeout_nao_e_repetido_para_nao_duplicar_envio()
    {
        var handler = new StubHandler(new TaskCanceledException("timeout"), HttpStatusCode.Created);

        await Assert.ThrowsAsync<TaskCanceledException>(() => CreateClient(handler).SendTextAsync("oi"));

        Assert.Single(handler.Requests);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Queue<object> _responses;
        private object _last;

        public List<(string Url, string Body)> Requests { get; } = [];

        // Cada item é um HttpStatusCode ou uma Exception; o último se repete se a fila acabar.
        public StubHandler(params object[] responses)
        {
            _responses = new Queue<object>(responses);
            _last = responses[^1];
        }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Requests.Add((request.RequestUri!.ToString(), await request.Content!.ReadAsStringAsync(cancellationToken)));

            var next = _responses.Count > 0 ? _responses.Dequeue() : _last;
            _last = next;

            if (next is Exception ex)
                throw ex;

            return new HttpResponseMessage((HttpStatusCode)next) { Content = new StringContent("{}") };
        }
    }
}
