namespace GoodReads.Services;

public class SessionService
{
    public string? NomeLogin { get; private set; }
    public string? Token { get; private set; }
    public int LibriLetti { get; private set; }
    public int PagineLette { get; private set; }
    public int RecensioniFatte { get; private set; }
    
    public void IniziaSessione(string username, string token, int recensioni, int libri, int pagine)
    {
        NomeLogin = username;
        Token = token;
        RecensioniFatte = recensioni;
        LibriLetti = libri;
        PagineLette = pagine;
    }

    public void TerminaSessione()
    {
        NomeLogin = null;
        Token = null;
        LibriLetti = 0;
        PagineLette = 0;
        RecensioniFatte = 0;
    }

    public void AggiornaStatistiche(int libri, int pagine)
    {
        LibriLetti = libri;
        PagineLette = pagine;
    }
    
    public bool IsLoggato => !string.IsNullOrEmpty(Token);
}