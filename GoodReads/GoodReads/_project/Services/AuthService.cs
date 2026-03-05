using System.Net.Http.Json;
using GoodReads.Models;

namespace GoodReads.Services;

public class AuthService
{
    private readonly HttpClient _client;
    private const string BaseUrl = "http://localhost:8080/api";
    private const string PyBaseUrl = "http://127.0.0.1:8001";

    public AuthService()
    {
        _client = new HttpClient();
    }

    // --- REGISTRAZIONE 
    public async Task<bool> RegistraUtenteAsync(string nome, string cognome, string username, string email, string password)
    {
        var utente = new Utente 
        { 
            Nome = nome, 
            Cognome = cognome,
            Username = username,
            Email = email, 
            Password = password 
        };
        
        try
        {
            var response = await _client.PostAsJsonAsync($"{BaseUrl}/register", utente);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Errore: " + ex.Message);
            return false;
        }
    }
    // --- CONTROLLO EMAIL REGISTRAZIONE
    public async Task<bool> CheckEmailExistAsync(string email)
    {
        try
        {
            var payload = new { Email = email };
            var response = await _client.PostAsJsonAsync($"{BaseUrl}/check-email", payload);
            if (response.IsSuccessStatusCode)
            {
                return true; 
            }
    
            if (response.StatusCode == System.Net.HttpStatusCode.NotFound) 
            {
                return false;
            }

            return false;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Errore durante il check email: {ex.Message}");
            return false; 
        }
    }
    // --- LOGIN 
    public async Task<LoginResponse?> LoginAsync(string username, string password)
    {
        var loginData = new LoginRequest
        {
            Username = username,
            Password = password
        };
        
        try
        {
            var response = await _client.PostAsJsonAsync($"{BaseUrl}/login", loginData);
            if (response.IsSuccessStatusCode)
            {
                var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
                return result;
            }
            return null;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Errore: " + ex.Message);
            return null;
        }
    }


    // --- RICHIESTA OTP
    public async Task<string> RequestOtpAsync(string email)
    {
        var payload = new { email = email };
        try
        {
            var response = await _client.PostAsJsonAsync($"{PyBaseUrl}/forgot-password", payload);
            if (response.IsSuccessStatusCode)
            {
                return "OK";
            }
            else if (response.StatusCode == System.Net.HttpStatusCode.NotFound)
            {
                return "NOT_FOUND";
            }
            else
            {
                return "ERROR";
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine("Errore Python (RequestOtp): " + ex.Message);
            return "CONNECTION_ERROR";
        }
    }

    // --- VERIFICA CODICE 
    public async Task<bool> VerifyOtpAsync(string email, string otp)
    {
        var payload = new { email = email, otp = otp };
        try
        {
            var response = await _client.PostAsJsonAsync($"{PyBaseUrl}/verify-otp", payload);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Errore Python (VerifyOtp): " + ex.Message);
            return false;
        }
    }

    // --- RESET PASS
    public async Task<bool> ResetPasswordAsync(string email, string otp, string newPassword)
    {
        var payload = new { email = email, otp = otp, new_password = newPassword };
        try
        {
            var response = await _client.PostAsJsonAsync($"{PyBaseUrl}/reset-password", payload);
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Errore Python (ResetPassword): " + ex.Message);
            return false;
        }
    }
}