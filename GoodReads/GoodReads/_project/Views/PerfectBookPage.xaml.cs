using GoodReads.Models;
using GoodReads.Services;
using System.Collections.ObjectModel;

namespace GoodReads.Views;

public partial class PerfectBookPage : ContentPage
{
    private readonly BookService _bookService;
    private readonly SessionService _sessionService;
    public ObservableCollection<QuizDomanda> Domande { get; set; } = new();
    public ObservableCollection<LibroUtente> LibriTrovati { get; set; } = new();

    private bool _quizCompletato = false;

    public PerfectBookPage(BookService bookService, SessionService sessionService)
    {
        InitializeComponent();
        BindingContext = this;

        _bookService = bookService;
        _sessionService = sessionService;
        UsernameLabel.Text = _sessionService.NomeLogin ?? "Ospite";

        LoadQuestions();
    }

    // --- CARICAMENTO DOMANDE
    private void LoadQuestions()
    {
        Domande.Clear();

        var d1 = new QuizDomanda
        {
            TestoDomanda = "1. Se dovessi descrivere questa persona con un aggettivo, quale sceglieresti?",
            Opzioni = new List<QuizOpzione>
            {
                new QuizOpzione { Testo = "Curiosa", Categoria = "fiction" },
                new QuizOpzione { Testo = "Sensibile", Categoria = "romance" },
                new QuizOpzione { Testo = "Avventurosa", Categoria = "fiction" },
                new QuizOpzione { Testo = "Riflessiva", Categoria = "philosophy" },
                new QuizOpzione { Testo = "Creativa", Categoria = "fiction" },
                new QuizOpzione { Testo = "Misteriosa", Categoria = "mystery" }
            }
        };
        Domande.Add(d1);

        var d2 = new QuizDomanda
        {
            TestoDomanda = "2. Se doveste partire insieme per un viaggio, dove andreste?",
            Opzioni = new List<QuizOpzione>
            {
                new QuizOpzione { Testo = "In una grande città", Categoria = "fiction" },
                new QuizOpzione { Testo = "In un paese lontano", Categoria = "fiction" },
                new QuizOpzione { Testo = "In un luogo storico", Categoria = "history" },
                new QuizOpzione { Testo = "In un mondo fantastico", Categoria = "fantasy" },
                new QuizOpzione { Testo = "In un futuro lontano", Categoria = "fantasy" },
                new QuizOpzione { Testo = "In un posto isolato e misterioso", Categoria = "thriller" }
            }
        };
        Domande.Add(d2);

        var d3 = new QuizDomanda
        {
            TestoDomanda = "3. Che tipo di storia lo/la coinvolge di più?",
            Opzioni = new List<QuizOpzione>
            {
                new QuizOpzione { Testo = "Una storia piena di colpi di scena", Categoria = "thriller" },
                new QuizOpzione { Testo = "Una storia d’amore intensa", Categoria = "romance" },
                new QuizOpzione { Testo = "Un mistero da risolvere", Categoria = "mystery" },
                new QuizOpzione { Testo = "Un viaggio in mondi immaginari", Categoria = "fantasy" },
                new QuizOpzione { Testo = "Una storia che fa riflettere", Categoria = "philosophy" },
                new QuizOpzione { Testo = "Una storia leggera e positiva", Categoria = "feelgood" }
            }
        };
        Domande.Add(d3);


        var d4 = new QuizDomanda
        {
            TestoDomanda = "4. Come preferisce leggere una storia?",
            Opzioni = new List<QuizOpzione>
            {
                new QuizOpzione { Testo = "Con una trama veloce", Categoria = "thriller" },
                new QuizOpzione { Testo = "Con personaggi profondi", Categoria = "fiction" },
                new QuizOpzione { Testo = "Con un messaggio importante", Categoria = "philosophy" },
                new QuizOpzione { Testo = "Con molta immaginazione", Categoria = "fantasy" },
                new QuizOpzione { Testo = "Con storie vere", Categoria = "history" },
                new QuizOpzione { Testo = "Con leggerezza e ironia", Categoria = "feelgood" }
            }
        };
        Domande.Add(d4);

        var d5 = new QuizDomanda
        {
            TestoDomanda = "5. Perché dovrebbe leggere questo libro?",
            Opzioni = new List<QuizOpzione>
            {
                new QuizOpzione { Testo = "Per evadere dalla realtà", Categoria = "fantasy" },
                new QuizOpzione { Testo = "Per capire meglio se stesso", Categoria = "philosophy" },
                new QuizOpzione { Testo = "Per emozionarsi", Categoria = "romance" },
                new QuizOpzione { Testo = "Per scoprire qualcosa di nuovo", Categoria = "history" },
                new QuizOpzione { Testo = "Per tenersi col fiato sospeso", Categoria = "mystery" },
                new QuizOpzione { Testo = "Per rilassarsi", Categoria = "feelgood" }
            }
        };
        Domande.Add(d5);
    }

    // --- GESTIONE CLICK RISPOSTA 
    private async void OnOpzioneTapped(object sender, TappedEventArgs e)
    {
        if (_quizCompletato) 
        {
            return;
        }

        if (e.Parameter is not QuizOpzione opzioneScelta) 
        {
            return;
        }

        var domanda = Domande.FirstOrDefault(d => d?.Opzioni?.Contains(opzioneScelta) ?? false);
        if (domanda?.Opzioni == null) 
        {
            return;
        }

        foreach (var opz in domanda.Opzioni)
        {
            opz.IsSelected = false;
        }
        opzioneScelta.IsSelected = true;

        var temp = Domande.ToList();
        Domande.Clear();
        foreach (var item in temp) 
        {
            Domande.Add(item);
        }

        await ControlFinish();
    }

    // --- CONTROLLA SE TUTTE LE RISPOSTE SONO DATE
    private async Task ControlFinish()
    {
        int risposteDate = Domande.Count(d => d?.Opzioni?.Any(o => o.IsSelected) ?? false);
        if (risposteDate == 5)
        {
            _quizCompletato = true;
            await CalcResult();
        }
    }

    // --- CALCOLO PUNTEGGIO
    private async Task CalcResult()
    {
        var scores = new Dictionary<string, int>();
        string firstResponse = string.Empty;
        bool firstResponseSave = false;

        if (Domande == null) 
        {
            return;
        }

        foreach (var domanda in Domande)
        {
            var opzioni = domanda?.Opzioni; 
            if (opzioni == null) 
            {
                continue;
            }
            
            var selezionata = opzioni.FirstOrDefault(o => o.IsSelected);
            if (selezionata != null)
            {
                string cat = selezionata.Categoria ?? string.Empty;
                if (!firstResponseSave) {
                    firstResponse = cat;
                    firstResponseSave = true;
                }

                if (scores.TryGetValue(cat, out int value))
                {
                    scores[cat] = value +1;
                }
                else
                {
                    scores[cat] = 1;
                } 
            }
        }

        string categoriaVincitrice = "";
        var vincitore = scores.OrderByDescending(x => x.Value).FirstOrDefault();
        
        if (vincitore.Key != null && vincitore.Value >= 2)
        {
            categoriaVincitrice = vincitore.Key;
        }
        else
        {
            categoriaVincitrice = firstResponse;
        }

        if (string.IsNullOrEmpty(categoriaVincitrice))
        {
            categoriaVincitrice = "fiction"; 
        }

        RisultatiContainer.IsVisible = true;
        LibriTrovati.Clear();

        await SearchBook(categoriaVincitrice);
    }

    private async Task SearchBook(string subject)
    {
        int casual = new Random().Next(0, 51);

        string query = $"subject:{subject}&startIndex={casual}";
        var risultati = await _bookService.SearchGoogleAsync(query);

        foreach(var libro in risultati)
        {
            bool hasImage = !string.IsNullOrEmpty(libro.Immagine) && !libro.Immagine.Contains("placeholder");
            bool linguaOk = libro.Lingua == "it" || libro.Lingua == "en";

            if (hasImage && linguaOk)
            {
                if(string.IsNullOrEmpty(libro.Descrizione)) 
                {
                    libro.Descrizione = "Nessuna descrizione disponibile.";
                }
                LibriTrovati.Add(libro);
            }
        }
    }


    // --- MODALE DETTAGLIO LIBRO
    private void OnBookClicked(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not LibroUtente libro) 
        {
            return;
        }

        ModalImgCopertina.Source = libro.Immagine;
        ModalLblTitolo.Text = libro.Titolo;
        ModalLblAutore.Text = libro.Autore;
        ModalLblDescrizione.Text = libro.Descrizione;

        BookDetailModal.IsVisible = true;
    }


    private void OnCloseModalClicked(object sender, EventArgs e)
    {
        BookDetailModal.IsVisible = false;
    }

    // --- RESET 
    private async void OnResetClicked(object sender, EventArgs e)
    {
        _quizCompletato = false;
        RisultatiContainer.IsVisible = false;
        LibriTrovati.Clear();

        if (Domande == null) 
        {
            return;
        }

        foreach(var d in Domande)
        {
            if (d?.Opzioni == null) 
            {
                continue;
            }

            foreach(var o in d.Opzioni)
            {
                o.IsSelected = false;
            }
        }

        var temp = Domande.ToList();
        Domande.Clear();
        foreach (var item in temp) 
        {
            Domande.Add(item);
        }

        await QuizScrollView.ScrollToAsync(0, 0, true);
    }


    // --- HOVER EFFETTI 
    private void OnBookHoverEnter(object sender, PointerEventArgs e)
    {
        if(sender is Border b) 
        {
            b.Scale = 1.05;
        }
    }
    private void OnBookHoverExit(object sender, PointerEventArgs e)
    {
        if(sender is Border b) 
        {
            b.Scale = 1.0;
        }
    }
    
    // --- NAVIGAZIONE HEADER 
    private async void OnBackClicked(object sender, EventArgs e) 
    {
        await Navigation.PopAsync();
    }
    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        _sessionService.TerminaSessione();
        await Shell.Current.GoToAsync("//LoginPage");
    }

    // --- HOVER 
    private void OnBackHoverEnter(object sender, PointerEventArgs e) 
    {
        BackArrow.TextColor = Color.FromArgb("#D9702F");
    }
    private void OnBackHoverExit(object sender, PointerEventArgs e) 
    {
        BackArrow.TextColor = Colors.Black;
    }
    private void OnLogoutHoverEnter(object sender, PointerEventArgs e)
    {
        BtnLogout.TextColor = Color.FromArgb("#D9702F");
    }
    private void OnLogoutHoverExit(object sender, PointerEventArgs e) 
    {
        BtnLogout.TextColor = Colors.Black;
    }

    // --- HOVER BOTTONE RESET
    private void OnResetHoverEnter(object sender, PointerEventArgs e)
    {
        BtnReset.BackgroundColor = Color.FromArgb("#424242"); 
    }

    private void OnResetHoverExit(object sender, PointerEventArgs e)
    {
        BtnReset.BackgroundColor = Colors.Gray;
    }


    // --- BOTTONE CHIUSURA MODALE
    private void OnCloseModalDetailsHoverEnter(object sender, PointerEventArgs e)
    {
        BtnCloseModalDet.TextColor = Color.FromArgb("#FF0000");
    }
    private void OnCloseModalDetailsHoverExit(object sender, PointerEventArgs e)
    {
        BtnCloseModalDet.TextColor = Colors.Grey;
    }
}