using System.Collections.ObjectModel;
using GoodReads.Models; 
using GoodReads.Services;

namespace GoodReads.Views;

public partial class ReviewsPage : ContentPage
{
    private readonly ReviewService _reviewService;
    private readonly SessionService _sessionService;
    private readonly BookService _bookService;
    private string _currentUser;
    public ObservableCollection<ReviewsUtente> RecensioniList { get; set; } = new();
    private List<ReviewsUtente> _allReviews = new(); 
    private bool _showMine = false;

    private ReviewsUtente? _reviewInEdit = null;
    private ReviewsUtente? _reviewToDelete = null;

    public ReviewsPage(ReviewService reviewService, SessionService sessionService, BookService bookService)
    {
        InitializeComponent();
        BindingContext = this;

        _reviewService = reviewService;
        _sessionService = sessionService;
        _bookService = bookService;

        _currentUser = _sessionService.NomeLogin ?? "Ospite";
        UsernameLabel.Text = _currentUser;

        GraficTab(true);
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CaricaRecensioni();
    }

    // --- RECUPERA LE RECENSIONI
    private async Task CaricaRecensioni()
    {
        var recensioni = await _reviewService.GetReviewsAsync();
        _allReviews.Clear();
        foreach (var r in recensioni)
        {
            var recensione = new ReviewsUtente
            {
                Id = r.Id, 
                Username = r.Username,
                TitoloLibro = r.TitoloLibro,
                AutoreLibro = r.AutoreLibro,
                Testo = r.Testo,
                VotoScrittura = r.VotoScrittura,
                VotoTrama = r.VotoTrama,
                VotoOriginalita = r.VotoOriginalita,
                IsMine = r.Username == _sessionService.NomeLogin
            };
            _allReviews.Add(recensione);
        }

        UpdateVisualList();
    }

    // --- MOSTRA LA RECENSIONI FILTRATE
    private void UpdateVisualList()
    {
        string query = SearchBar?.Text?.ToLower() ?? "";
        RecensioniList.Clear();

        var risultati = _allReviews.Where(r => 
        {
            string titoloSicuro = (r.TitoloLibro ?? "").ToLower();
            string autoreSicuro = (r.AutoreLibro ?? "").ToLower();
            bool matchTesto = string.IsNullOrEmpty(query) || titoloSicuro.Contains(query) ||  autoreSicuro.Contains(query);
            bool matchTab = !_showMine || r.IsMine;

            return matchTesto && matchTab;
        });
        foreach (var item in risultati)
        {
            RecensioniList.Add(item);
        }
    }

    // --- BARRA DI RICERCA PER LE RECENSIONI
    private void OnSearchBarTextChanged(object sender, TextChangedEventArgs e)
    {
        UpdateVisualList();
    }

    // --- GESTIONE GRAFICA SELETTORE LISTA RECENSIONI
    private void GraficTab(bool activeAll)
    {
        if (activeAll)
        {
            // Tab Tutte attiva
            TabAll.BackgroundColor = Colors.White;
            LblTabAll.TextColor = Colors.Black;
            LblTabAll.FontAttributes = FontAttributes.Bold;

            TabMine.BackgroundColor = Colors.Transparent;
            LblTabMine.TextColor = Colors.Gray;
            LblTabMine.FontAttributes = FontAttributes.None;
        }
        else
        {
            // Tab Le Mie attiva
            TabAll.BackgroundColor = Colors.Transparent;
            LblTabAll.TextColor = Colors.Gray;
            LblTabAll.FontAttributes = FontAttributes.None;

            TabMine.BackgroundColor = Colors.White;
            LblTabMine.TextColor = Colors.Black;
            LblTabMine.FontAttributes = FontAttributes.Bold;
        }
    }

    // --- TAB "TUTTE"
    private void OnTabAllClicked(object sender, EventArgs e)
    {
        _showMine = false;
        GraficTab(activeAll: true); 
        UpdateVisualList();
    }

    // --- TAB "MIE"
    private void OnTabMineClicked(object sender, EventArgs e)
    {
        _showMine = true;
        GraficTab(activeAll: false);
        UpdateVisualList();
    }


    // --- HELPER VOTO
    private int ParseVoto(string text)
    {
        if (int.TryParse(text, out int val)) 
        {
            return val;
        }
        return 0; 
    }

    // --- CREAZIONE / MODIFICA RECENSIONE
    private async void OnPublishReviewClicked(object sender, EventArgs e)
    {
        if(string.IsNullOrWhiteSpace(EntryTitolo.Text) || string.IsNullOrWhiteSpace(EntryAutore.Text) || string.IsNullOrWhiteSpace(EditorTesto.Text) )
        {
            ErrorInputOverlay.IsVisible = true;
            return;
        }

        int vScrittura = ParseVoto(EntryVotoScrittura.Text);
        int vTrama = ParseVoto(EntryVotoTrama.Text);
        int vOriginalita = ParseVoto(EntryVotoOriginalita.Text);

        if(vScrittura < 0 || vScrittura > 5 || vTrama < 0 || vTrama > 5 || vOriginalita < 0 || vOriginalita > 5)
        {
            ErrorVotesOverlay.IsVisible = true;
            return;
        }

        var recensione = new ReviewsUtente
        {
            Username = _sessionService.NomeLogin,
            TitoloLibro = EntryTitolo.Text,
            AutoreLibro = EntryAutore.Text,
            Testo = EditorTesto.Text,
            VotoScrittura = vScrittura,
            VotoTrama = vTrama,
            VotoOriginalita = vOriginalita
        };

        bool success;
        if (_reviewInEdit == null)
        {
            success = await _reviewService.AddReviewAsync(recensione);
        }
        else
        {
            recensione.Id = _reviewInEdit.Id; 
            success = await _reviewService.UpdateReviewAsync(recensione);
        }

        if (success)
        {
            await CaricaRecensioni(); 
            OnCloseWriteModalClicked(sender, e);
        }
    }
    // --- CHIUDE LA MODALE DI ERRORE MANCANZA DATI RECENSIONE 
    private void OnCloseErrorOverlayClicked(object sender, EventArgs e)
    {
        ErrorInputOverlay.IsVisible = false;
    }
    // --- CHIUDE LA MODALE DI ERRORE VOTI SBAGLIATI
    private void OnCloseErrorVotesOverlayClicked(object sender, EventArgs e)
    {
        ErrorVotesOverlay.IsVisible = false;
    }
    // --- CHIUDE LA MODALE DELLA RECENSIONE
    private void OnCloseWriteModalClicked(object sender, EventArgs e)
    {
        WriteReviewModal.IsVisible = false;
        _reviewInEdit = null;
        SearchBarLibro.Text = "";
    }


    // --- CANCELLAZIONE RECENSIONE
    private void OnDeleteReviewClicked(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not ReviewsUtente recensione)
        {
            return;
        }

        _reviewToDelete = recensione;
        DeleteConfirmationOverlay.IsVisible = true;
    }
    // --- CLICCO NO (ANNULLA)
    private void OnCancelDeleteOverlayClicked(object sender, EventArgs e)
    {
        DeleteConfirmationOverlay.IsVisible = false;
        _reviewToDelete = null; 
    }

    // --- CLICCO SI (ELIMINA)
    private async void OnConfirmDeleteOverlayClicked(object sender, EventArgs e)
    {
        DeleteConfirmationOverlay.IsVisible = false;

        if (_reviewToDelete == null) 
        {
            return;
        }

        if (_reviewToDelete.Id.HasValue) 
        {
            bool successo = await _reviewService.DeleteReviewAsync(_reviewToDelete.Id.Value);
            if (successo)
            {
                _allReviews.Remove(_reviewToDelete);
                UpdateVisualList(); 
            }
        }
    }


    // --- MODALE PUBBLICA RECENSIONE
    private void OnOpenWriteModalClicked(object sender, EventArgs e)
    {
        _reviewInEdit = null; 
        WriteReviewModal.IsVisible = true;
        ContainerSearchBook.IsVisible = true;
    
        EntryTitolo.Text = string.Empty;
        EntryAutore.Text = string.Empty;
        EditorTesto.Text = string.Empty;
        EntryVotoScrittura.Text = "0";
        EntryVotoTrama.Text = "0";
        EntryVotoOriginalita.Text = "0";
        
        LblModalTitle.Text = "Nuova Recensione";
        LblBtnAction.Text = "Pubblica";
        LblCountChar.Text = "0/400";
    }

    
    // --- MODALE MODIFICA RECENSIONE
    private void OnEditReviewClicked(object sender, TappedEventArgs e)
    {
        ContainerSearchBook.IsVisible = false;

        if (e.Parameter is not ReviewsUtente recensione) 
        {
            return;
        }

        _reviewInEdit = recensione;

        EntryTitolo.Text = recensione.TitoloLibro;
        EntryAutore.Text = recensione.AutoreLibro;
        EditorTesto.Text = recensione.Testo;
        EntryVotoScrittura.Text = recensione.VotoScrittura.ToString();
        EntryVotoTrama.Text = recensione.VotoTrama.ToString();
        EntryVotoOriginalita.Text = recensione.VotoOriginalita.ToString();

        int len = recensione.Testo?.Length ?? 0;
        LblCountChar.Text = $"{len}/400";

        LblModalTitle.Text = "Modifica Recensione";
        LblBtnAction.Text = "Salva";
        
        WriteReviewModal.IsVisible = true;
    }


    // --- TASTO INVIO BARRA DI RICERCA PER APERTURA MODALE LIBRO
    private void OnSearchBarTextChangedModal(object sender, TextChangedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(e.NewTextValue))
        {
            ListBookSearch.IsVisible = false;
        }
    }


    // --- PRESSIONE SUL LUBRO SCELTO PER RECUPERARE TITOLO E AUTORE
    private async void OnSearchBookPressed(object sender, EventArgs e)
    {
        string query = SearchBarLibro.Text; 
        if (string.IsNullOrWhiteSpace(query))
        {
            return;
        }

        var risultati = await _bookService.SearchGoogleAsync(query);
        var filteredResult = risultati.Where(libro => 
            !string.IsNullOrEmpty(libro.Immagine) && !libro.Immagine.Contains("placeholder")
        ).ToList();

        if (filteredResult.Count > 0)
        {
            if (LblTextResult != null)
            {
                LblTextResult.Text = $"Risultati per: \"{query}\"";
            }

            ListBookSearch.ItemsSource = filteredResult;
            SearchBookModal.IsVisible = true;
            NoResultsOverlay.IsVisible = false;
        }
        else
        {
            SearchBookModal.IsVisible = false;
            NoResultsOverlay.IsVisible = true;
        }
    }
    // --- SELEZIONE LIBRO
    private void OnBookItemTapped(object sender, TappedEventArgs e)
    {
        if (e.Parameter is not LibroUtente libro)
        {
            return;
        }
        
        EntryTitolo.Text = libro.Titolo;
        EntryAutore.Text = libro.Autore;
        
        SearchBarLibro.Text = string.Empty;       
        ListBookSearch.ItemsSource = null;  
        if(LblTextResult != null)
        {
            LblTextResult.Text = string.Empty;
        }
            
        SearchBookModal.IsVisible = false;
    }
    // --- CHIUSURA MANUALE MODALE RISULTATI
    private void OnCloseSearchModalClicked(object sender, EventArgs e)
    {
        SearchBookModal.IsVisible = false;
        SearchBarLibro.Text = string.Empty;
    }
    // --- CHIUDE LA MODALE NO RISULTATI
    private void OnCloseNoResultsClicked(object sender, EventArgs e)
    {
        NoResultsOverlay.IsVisible = false;
        SearchBarLibro.Text = string.Empty;
    }


    // --- NAGIVAZIONE INDIETRO E LOGOUT
    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        _sessionService.TerminaSessione();
        await Shell.Current.GoToAsync("//LoginPage");
    }


    // --- LUNGHEZZA TESTO
    private void OnEditorTextChanged(object sender, TextChangedEventArgs e)
    {
        int lunghezza = e.NewTextValue?.Length ?? 0;
        LblCountChar.Text = $"{lunghezza}/400";
        if (lunghezza == 400)
        {
            LblCountChar.TextColor = Colors.Red;
        }
        else
        {
            LblCountChar.TextColor = Colors.Gray;
        }
    }


    // --- HOOVER FRECCIA INDIETRO
    private void OnBackHoverEnter(object sender, PointerEventArgs e)
    {
        BackArrow.TextColor = Color.FromArgb("#D9702F");
    }
    private void OnBackHoverExit(object sender, PointerEventArgs e)
    {
        BackArrow.TextColor = Colors.Black;
    }


    // --- HOOVER LOGOUT
    private void OnLogoutHoverEnter(object sender, PointerEventArgs e)
    {
        BtnLogout.TextColor = Color.FromArgb("#D9702F");
    }
    private void OnLogoutHoverExit(object sender, PointerEventArgs e)
    {
        BtnLogout.TextColor = Colors.Black;
    }


    // --- HOVVER SCRITTURA RECENZIONE
    private void OnWriteHoverEnter(object sender, PointerEventArgs e) 
    {
        BtnWriteReview.BackgroundColor = Color.FromArgb("#FFB74D");
        LblWriteReview.TextColor = Colors.White;
        LblWriteIcon.TextColor = Colors.White;
    }
    private void OnWriteHoverExit(object sender, PointerEventArgs e) 
    {
        BtnWriteReview.BackgroundColor = Colors.White;
        LblWriteReview.TextColor = Colors.Gray;
        LblWriteIcon.TextColor = Colors.Gray;
    }


    // --- HOOVER BOTTONI MODALE SCRITTURA O MODIFICA
    private void OnCancelModalButtonHoverEnter(object sender, PointerEventArgs e) 
    { 
        if(sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#B0B0B0"); 
        }
    }
    private void OnCancelModalButtonHoverExit(object sender, PointerEventArgs e) 
    { 
        if(sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#F0F0F0"); 
        }
    }

    private void OnPubEditModalButtonHoverEnter(object sender, PointerEventArgs e) 
    { 
        if(sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#D9702F"); 
        }
    }
    private void OnPubEditModalButtonHoverExit(object sender, PointerEventArgs e) 
    {
        if(sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#FFB74D"); 
        }
    }


    // --- HOVER BOTTONE RICERCA
    private void OnSearchHoverEnter(object sender, PointerEventArgs e)
    {
        BtnSearch.BackgroundColor = Color.FromArgb("#D9702F");
    }
    private void OnSearchHoverExit(object sender, PointerEventArgs e)
    {
        BtnSearch.BackgroundColor = Color.FromArgb("#FFB74D");
    }


    // --- HOOVER MODIFICA RECENSIONE
    private void OnEditHoverEnter(object sender, PointerEventArgs e) 
    { 
        if (sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#FFB74D"); 
        }
    }
    private void OnEditHoverExit(object sender, PointerEventArgs e) 
    { 
        if (sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#FFE0B2"); 
        }
    }
    // --- HOOVER CANCELLA RECENSIONE
    private void OnDeleteHoverEnter(object sender, PointerEventArgs e) 
    { 
        if (sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#EF9A9A");
        } 
    }
    private void OnDeleteHoverExit(object sender, PointerEventArgs e) 
    { 
        if (sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#FFCCBC"); 
        }
    }


    // --- HOOVER CHIUSURA MODALE LIBRI
    private void OnCloseModalSearchHoverEnter(object sender, PointerEventArgs e)
    {
        BtnCloseModal.TextColor = Color.FromArgb("#FF0000");
    }
    private void OnCloseModalSearchHoverExit(object sender, PointerEventArgs e)
    {
        BtnCloseModal.TextColor = Colors.Grey;
    }


    // --- HOVER RIPROVA MODALE NO RISULTATI 
    private void OnErrorSearchHoverEnter(object sender, PointerEventArgs e)
    {
        BtnTryAgainSearch.BackgroundColor = Color.FromArgb("#BF6329");
    }

    private void OnErrorSearchHoverExit(object sender, PointerEventArgs e)
    {
        BtnTryAgainSearch.BackgroundColor = Color.FromArgb("#D9702F");
    }


    // --- HOVER RIPROVA MODALE DATI MANCANTI 
    private void OnErrorInputModalHoverEnter(object sender, PointerEventArgs e)
    {
        BtnErrorDati.BackgroundColor = Color.FromArgb("#BF360C");
    }

    private void OnErrorInputModalHoverExit(object sender, PointerEventArgs e)
    {
        BtnErrorDati.BackgroundColor = Color.FromArgb("#E65100");
    }


    // --- HOVER RIPROVA MODALE VOTI MANCANTI 
    private void OnErrorVoteModalHoverEnter(object sender, PointerEventArgs e)
    {
        BtnErrorVote.BackgroundColor = Color.FromArgb("#E65100");
    }

    private void OnErrorVoteModalHoverExit(object sender, PointerEventArgs e)
    {
        BtnErrorVote.BackgroundColor = Color.FromArgb("#EF6C00");
    }

    // --- BOTTONE ANNULA ELIMINAZIONE
    private void OnCnancelDelateModalHoverEnter(object sender, PointerEventArgs e) 
    { 
        if(sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#B0B0B0"); 
        }
    }
    private void OnCnancelDelateModalHoverExit(object sender, PointerEventArgs e) 
    { 
        if(sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#F0F0F0"); 
        }
    }

    // --- BOTTONE CONFERMA ELIMINAZIONE
    private void OnConfirmDeleteModalHoverEnter(object sender, PointerEventArgs e) 
    { 
        if(sender is Border b) 
        {
            b.BackgroundColor = Colors.Red; 
        }
    }
    private void OnConfirmDelateModalHoverExit(object sender, PointerEventArgs e) 
    { 
        if(sender is Border b) 
        {
            b.BackgroundColor = Color.FromArgb("#D32F2F"); 
        }
    }
}