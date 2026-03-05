using System.Net.Http.Json;
using GoodReads.Models;
using System.Net.Http.Headers;

namespace GoodReads.Services;

public class ReviewService
{
    private readonly HttpClient _client;
    private readonly SessionService _sessionService;
    private const string BaseUrl = "http://localhost:8080/api"; 

    public ReviewService(SessionService sessionService)
    {
        _client = new HttpClient();
        _sessionService = sessionService;
    }


    // --- HELPER PER IL TOKEN 
    private bool SetAuthorizationHeader()
    {
        var token = _sessionService.Token;
        if (string.IsNullOrEmpty(token))
        {
            _client.DefaultRequestHeaders.Authorization = null;
            return false;
        }
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return true;
    }


    // --- RECUPERA LE RECENSIONI
    public async Task<List<ReviewsUtente>> GetReviewsAsync()
    {
        try
        {
            if (!SetAuthorizationHeader()) 
            {
                return new List<ReviewsUtente>();
            }
            
            var recensioni = await _client.GetFromJsonAsync<List<ReviewsUtente>>($"{BaseUrl}/getreviews");
            return recensioni ?? new List<ReviewsUtente>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore GetReviews: {ex.Message}");
        }
        return new List<ReviewsUtente>();
    }

    // --- AGGIUNGI RECENSIONE
    public async Task<bool> AddReviewAsync(ReviewsUtente recensione)
    {
        try
        {
            if (!SetAuthorizationHeader())
            {
                return false;
            }

            var response = await _client.PostAsJsonAsync($"{BaseUrl}/addreview", recensione);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore AggiungiReview: {ex.Message}");
            return false;
        }
    }

    // --- AGGIORNA RECENSIONE
    public async Task<bool> UpdateReviewAsync(ReviewsUtente recensione)
    {
        try
        {
            if (!SetAuthorizationHeader())
            {
                return false;
            }

            var response = await _client.PutAsJsonAsync($"{BaseUrl}/updatereview", recensione);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore AggiornaReview: {ex.Message}");
            return false;
        }
    }

    // --- ELIMINA RECENSIONE
    public async Task<bool> DeleteReviewAsync(int idRecensione)
    {
        try
        {
            if (!SetAuthorizationHeader())
            {
                return false;
            }

            var response = await _client.DeleteAsync($"{BaseUrl}/deletereview?id={idRecensione}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore EliminaReview: {ex.Message}");
            return false;
        }
    }
}