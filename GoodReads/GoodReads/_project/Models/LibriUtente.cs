namespace GoodReads.Models;

public class LibroUtente
{
    public int? Id { get; set; }
    public string? Username { get; set; } 
    public string? Titolo { get; set; }
    public string? Autore { get; set; }
    public string? Immagine { get; set; }
    public int? NumeroPagine { get; set; }
    public bool IsRead { get; set; }

    public string? Descrizione { get; set; }
    public string? Lingua { get; set; }

    public string? IconaBottone { get; set; } = "\uf067";
    public Color ColoreIcona { get; set; } = Color.FromArgb("#7986CB");
    public bool IsAzioneAbilitata { get; set; } = true;
    public bool IsDaCancellare { get; set; } = false;
    public bool IsDaLeggere { get; set; } = false;
    public Color ColoreSfondo { get; set; } = Colors.White;
    public Color ColoreHover { get; set; } = Colors.White;
}


// --- CLASSI PER LEGGERE LA RISPOSTA DI GOOGLE 
public class GoogleBooksResponse
{
    public List<GoogleItem>? Items { get; set; }
}

public class GoogleItem
{
    public VolumeInfo? VolumeInfo { get; set; }
}

public class VolumeInfo
{
    public string? Title { get; set; }
    public List<string>? Authors { get; set; }
    public ImageLinks? ImageLinks { get; set; }
    public int? PageCount { get; set; }
    public string? Description { get; set; }
    public string? Language { get; set; }

    // Formatta degli Autori
    public string AuthorsDisplay
    {
        get
        {
            if (Authors != null && Authors.Count > 0)
            {
                return string.Join(", ", Authors);
            }
            
            return "Autore sconosciuto";
        }
    }
    // Corregge le Immagini
    public string ThumbnailSecure
    {
        get
        {
            if (ImageLinks != null && ImageLinks.Thumbnail != null)
            {
                return ImageLinks.Thumbnail.Replace("http://", "https://");
            }

            return "https://via.placeholder.com/150";
        }
    }
}

public class ImageLinks
{
    public string? Thumbnail { get; set; }
}