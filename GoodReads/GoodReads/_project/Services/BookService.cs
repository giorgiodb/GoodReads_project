using System.Net.Http.Json;
using GoodReads.Models;
using System.Net.Http.Headers;

namespace GoodReads.Services;

public class BookService
{
    private readonly HttpClient _client;
    private readonly HttpClient _googleClient;
    private readonly SessionService _sessionService;
    private const string BaseUrl = "http://localhost:8080/api"; 

    public BookService(SessionService sessionService)
    {
        _client = new HttpClient();
        _googleClient = new HttpClient();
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

    // --- CERCA SU GOOGLE BOOKS 
    public async Task<List<LibroUtente>> SearchGoogleAsync(string query)
    {
        try
        {
            string url = $"https://www.googleapis.com/books/v1/volumes?q={query}&maxResults=20";

            var response = await _googleClient.GetFromJsonAsync<GoogleBooksResponse>(url);
            if (response?.Items == null) 
            {
                return new List<LibroUtente>();
            }
            return response.Items.Select(item => new LibroUtente
            {
                Titolo = item.VolumeInfo?.Title ?? "Titolo Sconosciuto",
                Autore = item.VolumeInfo?.AuthorsDisplay ?? "Autore Sconosciuto",
                Immagine = item.VolumeInfo?.ThumbnailSecure ?? "https://via.placeholder.com/150",
                NumeroPagine = item.VolumeInfo?.PageCount ?? 0,
                Descrizione = item.VolumeInfo?.Description ?? "Nessuna descrizione disponibile.",
                Lingua = item.VolumeInfo?.Language,
                Username = ""
            }).ToList();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore Google Books: {ex.Message}");
            return new List<LibroUtente>();
        }
    }

    // --- RECUPERA LA LIBRERIA
    public async Task<List<LibroUtente>> GetMyLibraryAsync()
    {
        try
        {
            if (!SetAuthorizationHeader()) 
            {
                return new List<LibroUtente>();
            }

            var libri = await _client.GetFromJsonAsync<List<LibroUtente>>($"{BaseUrl}/mybooks");
            return libri ?? new List<LibroUtente>();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore Backend Get: {ex.Message}");
            return new List<LibroUtente>();
        }
    }

    // --- AGGIUNGI LIBRO
    public async Task<bool> AddBookAsync(LibroUtente libro)
    {
        try
        {   
            if (!SetAuthorizationHeader())
            {
                return false;
            }
            
            var response = await _client.PostAsJsonAsync($"{BaseUrl}/addbook", libro);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore Backend Post: {ex.Message}");
            return false;
        }
    }

    // --- ELIMINA LIBRO
    public async Task<bool> DeleteBookAsync(int idLibro)
    {
        try
        {
            if (!SetAuthorizationHeader())
            {
                return false;
            }

            var response = await _client.DeleteAsync($"{BaseUrl}/deletebook?id={idLibro}");
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore Delete: {ex.Message}");
            return false;
        }
    }

    // --- SEGNA LIBRO COME LETTO
    public async Task<bool> MarkAsReadAsync(int idLibro, int numeroPagine)
    {
        try
        {
            if (!SetAuthorizationHeader())
            {
                return false;
            }
            var payload = new { Id = idLibro, NumeroPagine = numeroPagine };
            var response = await _client.PutAsJsonAsync($"{BaseUrl}/markasread", payload);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore MarkAsRead: {ex.Message}");
            return false;
        }
    }
}