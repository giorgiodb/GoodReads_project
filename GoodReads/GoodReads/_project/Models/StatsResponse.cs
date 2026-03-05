namespace GoodReads.Models;

public class StatsResponse
{
    public UserLevel? UserLevel { get; set; }
    public KpiGenerali? KpiGenerali { get; set; }
    public List<StoricoMensile>? StoricoMensile { get; set; }
}

public class UserLevel
{
    public string? Nome { get; set; }
    public string? Prossimo { get; set; }
    public int XpTotali { get; set; }
    public int XpMancanti { get; set; }
    public double ProgressoPercentuale { get; set; } 
}

public class KpiGenerali
{
    public int LibriTotali { get; set; }
    public int PagineTotali { get; set; }
    public int OreTotali { get; set; }
    public int RecensioniTotali { get; set; }
    public string? TassoRecensioni { get; set; }
    public string? LibroRecord { get; set; }
    public int PagineRecord { get; set; }
    public string? ImmagineLibroRecord { get; set; }
}

public class StoricoMensile
{
    public string? Periodo { get; set; }
    public int Anno { get; set; }
    public int LibriLetti { get; set; }
    public int PagineLette { get; set; }
    public int RecensioniFatte { get; set; }
}