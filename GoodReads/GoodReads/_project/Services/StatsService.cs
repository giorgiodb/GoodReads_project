using System.Net.Http.Headers;
using System.Net.Http.Json;
using GoodReads.Models;

namespace GoodReads.Services;

public class StatsService
{
    private readonly HttpClient _client;
    private readonly SessionService _sessionService;
    private const string BaseUrl = "http://localhost:8080/api"; 

    public StatsService(SessionService sessionService)
    {
        _client = new HttpClient();
        _sessionService = sessionService;
    }

    // --- HELPER PER IL TOKEN
    private bool SetAuthorizationHeader()
    {
        var token = _sessionService.Token;
        if (string.IsNullOrWhiteSpace(token))
        {
            _client.DefaultRequestHeaders.Authorization = null;
            return false;
        }
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return true;
    }

    public async Task<StatsResponse?> GetStatsAsync()
    {
        try
        {
            if (!SetAuthorizationHeader()) 
            {
                return null;
            }

            var stats = await _client.GetFromJsonAsync<StatsResponse>($"{BaseUrl}/stats");
            return stats;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore Service Stats: {ex.Message}");
        }
        return null;
    }
}
