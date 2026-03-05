using System.Collections.ObjectModel;
using GoodReads.Models;
using GoodReads.Services;

namespace GoodReads.Views;

public partial class LibraryPage : ContentPage
{
    private readonly BookService _bookService;
    private readonly SessionService _sessionService;
    private string _currentUser;
    private List<LibroUtente> _libriPossedutiCache = new();
    private LibroUtente? _libroInSospeso;
    private bool _tabToReadActive = true;
    public ObservableCollection<LibroUtente> LibriVisualizzati { get; set; } = new();
    public ObservableCollection<LibroUtente> RisultatiRicerca { get; set; } = new();

    private enum TipoAzione { Aggiungi, Rimuovi, SegnaComeLetto }
    private TipoAzione _azioneCorrente;

    public LibraryPage(BookService bookService, SessionService sessionService)
    {
        InitializeComponent();
        BindingContext = this;

        _bookService = bookService;
        _sessionService = sessionService;

        _currentUser = _sessionService.NomeLogin ?? "Ospite";
        UsernameLabel.Text = _currentUser;

        GraficTab(true);
    }

    // --- REFRESH AUTOMATICO
    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CaricaLibreria();
    }


    // --- RECUPERA I DATI DAL DB E LI MOSTRA
    private async Task CaricaLibreria()
    {
        var libri = await _bookService.GetMyLibraryAsync();
        _libriPossedutiCache.Clear();
    
        foreach (var libro in libri)
        {
            libro.IconaBottone = "\uf00d";
            libro.ColoreIcona = Colors.Red;
            libro.IsDaCancellare = !libro.IsRead;
            libro.IsAzioneAbilitata = true;
            libro.ColoreHover = Color.FromArgb("#FFCDD2");
    
            libro.IsDaLeggere = !libro.IsRead;
            _libriPossedutiCache.Add(libro);
        }

        UpdateFilteredList();
    }


    // --- FILTRA I LIBRI DA LEGGERE E LETTI
    private void UpdateFilteredList()
    {
        LibriVisualizzati.Clear();
        IEnumerable<LibroUtente> libriShow;

        if (_tabToReadActive)
        {
            libriShow = _libriPossedutiCache.Where(libro => libro.IsDaLeggere == true);
        }
        else
        {
            libriShow = _libriPossedutiCache.Where(libro => libro.IsDaLeggere == false);
        }

        foreach (var libro in libriShow)
        {
            LibriVisualizzati.Add(libro);
        }
    }

    // --- GRAFICA SELETTORE
    private void GraficTab(bool activeAll)
    {
        if (activeAll)
        {
            // Tab Da leggere attiva
            TabAll.BackgroundColor = Colors.White;
            LblTabAllBook.TextColor = Colors.Black;
            LblTabAllBook.FontAttributes = FontAttributes.Bold;

            TabRead.BackgroundColor = Colors.Transparent;
            LblTabReadBook.TextColor = Colors.Gray;
            LblTabReadBook.FontAttributes = FontAttributes.None;

            LblCountLetti.IsVisible = false;
            BorderCountLetti.IsVisible = false;
        }
        else
        {
            // Tab Letti attiva
            TabAll.BackgroundColor = Colors.Transparent;
            LblTabAllBook.TextColor = Colors.Gray;
            LblTabAllBook.FontAttributes = FontAttributes.None;

            TabRead.BackgroundColor = Colors.White;
            LblTabReadBook.TextColor = Colors.Black;
            LblTabReadBook.FontAttributes = FontAttributes.Bold;

            LblCountLetti.IsVisible = true;
            BorderCountLetti.IsVisible = true;
            LblCountLetti.Text = $"Libri letti: {_sessionService.LibriLetti}";
        }
    }
    // --- TAB "Da Leggere"
    private void OnTabAllClicked(object sender, EventArgs e)
    {
        _tabToReadActive = true;
        GraficTab(activeAll: true);
        UpdateFilteredList();
    }
    // --- TAB "Letti"
    private void OnTabReadClicked(object sender, EventArgs e)
    {
        _tabToReadActive = false;
        GraficTab(activeAll: false);
        UpdateFilteredList();
    }

    // --- RICERCA
    private async void OnSearchPressed(object sender, EventArgs e)
    {
        string query = BookSearchBar.Text;
        LblTitoloCercato.Text = $"{query}";
        BookSearchBar.Text = string.Empty;

        if (string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        var risultati = await _bookService.SearchGoogleAsync(query);
        if (risultati.Count > 0)
        {
            RisultatiRicerca.Clear();

            foreach (var libro in risultati)
            {
                if (string.IsNullOrEmpty(libro.Immagine) || libro.Immagine.Contains("placeholder"))
                    continue;

                // Logica Controllo Doppioni
                bool posseduto = _libriPossedutiCache.Any(x => 
                    string.Equals(x.Titolo, libro.Titolo, StringComparison.OrdinalIgnoreCase) && 
                    string.Equals(x.Autore, libro.Autore, StringComparison.OrdinalIgnoreCase) && 
                    string.Equals(x.Immagine, libro.Immagine, StringComparison.OrdinalIgnoreCase));

                if (posseduto)
                {
                    libro.IconaBottone = "\uf00c"; 
                    libro.ColoreIcona = Colors.Green;
                    libro.ColoreSfondo = Color.FromArgb("#C8E6C9");
                    libro.ColoreHover = Color.FromArgb("#C8E6C9");
                    libro.IsAzioneAbilitata = false; 
                }
                else
                {
                    libro.IconaBottone = "\uf067"; 
                    libro.ColoreIcona = Color.FromArgb("#7986CB");
                    libro.ColoreSfondo = Colors.White; 
                    libro.ColoreHover = Color.FromArgb("#C5CAE9");
                    libro.IsAzioneAbilitata = true;
                }

                RisultatiRicerca.Add(libro);
            }

            SearchResultsModal.IsVisible = true;
        }
        else
        {
            NoResultsOverlay.IsVisible = true;
        }
    }

    // --- CHIUDI MODALE RICERCA
    private void OnCloseModalSearchClicked(object sender, EventArgs e)
    {
        SearchResultsModal.IsVisible = false;
        RisultatiRicerca.Clear();
    }

    // --- CHIUDI MODALE NO RISULTATI
    private void OnCloseNoResultsClicked(object sender, EventArgs e)
    {
        NoResultsOverlay.IsVisible = false;
    }

    
    // --- FUNZIONE APERTURA MODALE
    private void OpenModalConfirm(LibroUtente libro, TipoAzione azione)
    {
        _libroInSospeso = libro;
        _azioneCorrente = azione;

        switch (azione)
        {
            case TipoAzione.SegnaComeLetto:
                LblMessaggioConferma.Text = $"Hai finito di leggere '{libro.Titolo}'?";
                BtnSi.Text = "Sì, finito!";
                SetConfirmColor(Color.FromArgb("#66BB6A"));
                break;

            case TipoAzione.Rimuovi:
                LblMessaggioConferma.Text = $"Vuoi rimuovere '{libro.Titolo}' dalla libreria?";
                BtnSi.Text = "Rimuovi";
                SetConfirmColor(Color.FromArgb("#EF5350"));
                break;

            case TipoAzione.Aggiungi:
                LblMessaggioConferma.Text = $"Vuoi aggiungere '{libro.Titolo}' alla tua libreria?";
                BtnSi.Text = "Aggiungi";
                SetConfirmColor(Color.FromArgb("#7986CB"));
                break;
        }

        ConfirmationOverlay.IsVisible = true;
    }
    // --- HELPER COLORI
    private void SetConfirmColor(Color colore)
    {
        if (BtnSi.Parent is Border borderParent)
        {
            borderParent.BackgroundColor = colore;
        }
    }

    // --- BOTTONE MODALE PER CONFERMA LETTURA
    private void OnTapReadBookClicked(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not LibroUtente libro || !libro.Id.HasValue)
        {
            return;
        }

        OpenModalConfirm(libro, TipoAzione.SegnaComeLetto);
    }

    // --- BUTTONI MODALI RIMOZIONE/AGGIUNTA ELEMENTI
    private void OnActionTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not LibroUtente libro || !libro.IsAzioneAbilitata)
        {
            return;
        }

        if (libro.IsDaCancellare)
        {
            OpenModalConfirm(libro, TipoAzione.Rimuovi);
        }
        else
        {
            OpenModalConfirm(libro, TipoAzione.Aggiungi);
        }
    }
    // --- BOTTONE "ANNULLA"
    private void OnAnnullaModalClicked(object sender, EventArgs e)
    {
        ConfirmationOverlay.IsVisible = false;
        _libroInSospeso = null;
    }
    // --- BOTTONE "CONFERMA"
    private async void OnConfermaModalClicked(object sender, EventArgs e)
    {
        if (_libroInSospeso == null)
        {
            return;
        }
        ConfirmationOverlay.IsVisible = false;

        switch (_azioneCorrente)
        {
            case TipoAzione.Rimuovi:
                if (_libroInSospeso.Id.HasValue)
                {
                    bool successDelete = await _bookService.DeleteBookAsync(_libroInSospeso.Id.Value);
                    if (successDelete) 
                    {
                        await CaricaLibreria();
                    }
                }
                break;

            case TipoAzione.Aggiungi:
                _libroInSospeso.Username = _currentUser;
                bool successAdd = await _bookService.AddBookAsync(_libroInSospeso);
                if (successAdd)
                {
                    _libriPossedutiCache.Add(_libroInSospeso);
                
                    _libroInSospeso.IconaBottone = "\uf00c"; 
                    _libroInSospeso.ColoreIcona = Colors.Green;
                    _libroInSospeso.ColoreSfondo = Color.FromArgb("#C8E6C9");
                    _libroInSospeso.ColoreHover = Color.FromArgb("#C8E6C9");
                    _libroInSospeso.IsAzioneAbilitata = false;

                    int index = RisultatiRicerca.IndexOf(_libroInSospeso);
                    if (index != -1) 
                    {
                        RisultatiRicerca[index] = _libroInSospeso;
                    }

                    await CaricaLibreria();
                }
                break;

            case TipoAzione.SegnaComeLetto:
                int pagineLibro = _libroInSospeso.NumeroPagine ?? 0;
                if (_libroInSospeso.Id.HasValue)
                {
                    bool successoMark = await _bookService.MarkAsReadAsync(_libroInSospeso.Id.Value, pagineLibro);
                    if (successoMark)
                    {
                        int nuoviLibri = _sessionService.LibriLetti + 1;
                        int nuovePagine = _sessionService.PagineLette + pagineLibro;
                        _sessionService.AggiornaStatistiche(nuoviLibri, nuovePagine);

                        var itemCache = _libriPossedutiCache.FirstOrDefault(x => x.Id == _libroInSospeso.Id);
                        if (itemCache != null)
                        {
                            itemCache.IsRead = true;
                            itemCache.IsDaLeggere = false;
                            itemCache.IsDaCancellare = false;
                        }
                        UpdateFilteredList();
                    }
                }
            break;
        }

        _libroInSospeso = null;
    }


    // --- BACK TO HOME PAGE
    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
    

    // --- LOGOUT 
    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        _sessionService.TerminaSessione();
        await Shell.Current.GoToAsync("//LoginPage");
    }
    

    // --- HOVER BACK
    private void OnBackHoverEnter(object sender, PointerEventArgs e)
    {
        BackArrow.TextColor = Color.FromArgb("#D9702F");
    }
    private void OnBackHoverExit(object sender, PointerEventArgs e)
    {
        BackArrow.TextColor = Colors.Black;
    }


    // --- HOVER LOGOUT
    private void OnLogoutHoverEnter(object sender, PointerEventArgs e)
    {
        BtnLogout.TextColor = Color.FromArgb("#D9702F");
    }
    private void OnLogoutHoverExit(object sender, PointerEventArgs e)
    {
        BtnLogout.TextColor = Colors.Black;
    }


    // --- HOVER SEARCH
    private void OnSearchHoverEnter(object sender, PointerEventArgs e)
    {
        BtnSearch.BackgroundColor = Color.FromArgb("#5C6BC0");
    }
    private void OnSearchHoverExit(object sender, PointerEventArgs e)
    {
        BtnSearch.BackgroundColor = Color.FromArgb("#7986CB");
    }


    // --- HOVER ACTION ADD E REMOVE BOOKS
    private void OnButtonHoverEnter(object sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            if (border.BindingContext is LibroUtente libro && libro.IsAzioneAbilitata)
            {
                border.BackgroundColor = libro.ColoreHover;
            }
        }
    }
    private void OnButtonHoverExit(object sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            border.ClearValue(Border.BackgroundColorProperty);
        }
    }


    // --- CHIUDO MODALE RICERCA
    private void OnCloseModalSearchHoverEnter(object sender, PointerEventArgs e)
    {
        BtnCloseModal.TextColor = Color.FromArgb("#FF0000");
    }
    private void OnCloseModalSearchHoverExit(object sender, PointerEventArgs e)
    {
        BtnCloseModal.TextColor = Colors.Grey;
    }


    // --- HOVER ANNULLA ADD E REMOVE MODAL
    private void OnAnnullaModalHoverEnter(object sender, PointerEventArgs e)
    {
        if(sender is Border border)
        {
            border.BackgroundColor = Color.FromArgb("#B0B0B0");
        }
    }
    private void OnAnnullaModalHoverExit(object sender, PointerEventArgs e)
    {
        if(sender is Border border) 
        {
            border.BackgroundColor = Color.FromArgb("#E0E0E0");
        }
    }


    // --- HOVER CONFERMA ADD, REMOVE, MARK
    private void OnConfermaModalHoverEnter(object sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            switch (_azioneCorrente)
            {
                case TipoAzione.Rimuovi:
                    border.BackgroundColor = Colors.Red;
                    break;

                case TipoAzione.Aggiungi:
                    border.BackgroundColor = Color.FromArgb("#3F51B5");
                    break;

                case TipoAzione.SegnaComeLetto:
                    border.BackgroundColor = Color.FromArgb("#2E7D32");
                    break;
            }
        }
    }

    // --- HOVER USCITA (Colore Originale)
    private void OnConfermaModalHoverExit(object sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            switch (_azioneCorrente)
            {
                case TipoAzione.Rimuovi:
                    border.BackgroundColor = Color.FromArgb("#EF5350");
                    break;

                case TipoAzione.Aggiungi:
                    border.BackgroundColor = Color.FromArgb("#7986CB");
                    break;

                case TipoAzione.SegnaComeLetto:
                    border.BackgroundColor = Color.FromArgb("#66BB6A");
                    break;
            }
        }
    }


    // --- HOVER RIPROVA MODALE NO RISULTATI 
    private void OnErrorSearchHoverEnter(object sender, PointerEventArgs e)
    {
        BtnTryAgainSearch.BackgroundColor = Color.FromArgb("#5C6BC0");
    }

    private void OnErrorSearchHoverExit(object sender, PointerEventArgs e)
    {
        BtnTryAgainSearch.BackgroundColor = Color.FromArgb("#7986CB");
    }   


    // --- HOVER LIBRO LETTO  
    private void OnToReadBookHoverEnter(object sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            border.BackgroundColor = Color.FromArgb("#C5A3D6");
        }
    }

    private void OnToReadBookHoverExit(object sender, PointerEventArgs e)
    {
        if (sender is Border border)
        {
            border.BackgroundColor = Colors.White;
        }
    }
}