namespace GoodReads.Models;
public class LoginResponse
{
    public string? Message { get; set; }
    public string? Username { get; set; }
    public string? Token { get; set; }
    public int ReviewCount { get; set; }
    public int BookCount { get; set; }
    public int PageCount { get; set; }
}