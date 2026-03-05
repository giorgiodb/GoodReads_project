namespace GoodReads.Models;

public class QuizOpzione
{
    public string? Testo { get; set; }      
    public string? Categoria { get; set; }
    public bool IsSelected { get; set; }   
    
    // --- PROPRIETÀ GRAFICHE PER IL CAMBIO STATO 
    public string Icona => IsSelected ? "\uf00c" : "\uf096";
    public Color ColoreIcona => IsSelected ? Colors.Black : Colors.LightGray;
    public Color ColoreBordo => IsSelected ? Colors.Black : Colors.Transparent;
    public double SpessoreBordo => IsSelected ? 2 : 0;
    public Color ColoreSfondo => Color.FromArgb("#F5F5F5");
    
}

public class QuizDomanda
{
    public string? TestoDomanda { get; set; }
    public List<QuizOpzione>? Opzioni { get; set; }
}