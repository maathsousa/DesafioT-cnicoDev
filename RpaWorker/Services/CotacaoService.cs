using System.Text.Json;
using RpaWorker.Models;

namespace RpaWorker.Services;

public class CotacaoService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<CotacaoService> _logger;

    private const string Url = "https://economia.awesomeapi.com.br/json/last/USD-BRL,EUR-BRL,BTC-BRL";

    public CotacaoService(HttpClient httpClient, ILogger<CotacaoService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<List<Cotacao>> ObterCotacoesAsync()
    {
        var resultado = new List<Cotacao>();

        try
        {
            var response = await _httpClient.GetStringAsync(Url);
            var json = JsonDocument.Parse(response);

            foreach (var item in json.RootElement.EnumerateObject())
            {
                var dados = item.Value;

                resultado.Add(new Cotacao
                {
                    Moeda = dados.GetProperty("name").GetString() ?? item.Name,
                    Valor = decimal.Parse(dados.GetProperty("bid").GetString() ?? "0",
                        System.Globalization.CultureInfo.InvariantCulture),
                    Variacao = decimal.Parse(dados.GetProperty("pctChange").GetString() ?? "0",
                        System.Globalization.CultureInfo.InvariantCulture),
                    ColetadoEm = DateTime.UtcNow
                });
            }

            _logger.LogInformation("Cotações coletadas com sucesso: {Count} moedas.", resultado.Count);
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "Falha de rede ao buscar cotações. Tentará novamente no próximo ciclo.");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Erro inesperado ao processar cotações.");
        }

        return resultado;
    }
}
