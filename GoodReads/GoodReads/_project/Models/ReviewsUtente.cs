namespace GoodReads.Models;

public class ReviewsUtente
{
    public int? Id { get; set; }
    public string? Username { get; set; }
    public string? TitoloLibro { get; set; }
    public string? AutoreLibro { get; set; }
    public string? Testo { get; set; }
    public bool IsMine { get; set; } 
    public int VotoScrittura { get; set; }
    public int VotoTrama { get; set; }
    public int VotoOriginalita { get; set; }

    public string StelleScrittura => CreateStars(VotoScrittura);
    public string StelleTrama => CreateStars(VotoTrama);
    public string StelleOriginalita => CreateStars(VotoOriginalita);


    private static string CreateStars(int voto)
    {
        if (voto > 5) 
        {
            voto = 5;
        }
        if (voto < 0) 
        {
            voto = 0;
        }
        return new string('★', voto) + new string('☆', 5 - voto);
    }
}