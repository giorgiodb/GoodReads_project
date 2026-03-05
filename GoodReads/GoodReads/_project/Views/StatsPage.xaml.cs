using GoodReads.Models;
using GoodReads.Services;
using System.Collections.ObjectModel;

namespace GoodReads.Views;

public partial class StatsPage : ContentPage
{
    private readonly SessionService _sessionService;
    private readonly StatsService _statsService;

    private List<StoricoMensile> _storicoCompleto = new();

    private UserLevel? _userLevel;
    public UserLevel? UserLevel
    {
        get => _userLevel;
        set { _userLevel = value; OnPropertyChanged(); }
    }

    private KpiGenerali? _kpiGenerali;
    public KpiGenerali? KpiGenerali
    {
        get => _kpiGenerali;
        set { _kpiGenerali = value; OnPropertyChanged(); }
    }

    public ObservableCollection<StoricoMensile> StoricoVisualizzato { get; set;} = new();

    private int _annoSelezionato;
    public int AnnoSelezionato
    {
        get => _annoSelezionato;
        set { _annoSelezionato = value; OnPropertyChanged(); }
    }

	public StatsPage(SessionService sessionService, StatsService statsService)
	{
		InitializeComponent();

        _sessionService = sessionService;
        _statsService = statsService;
        
        BindingContext = this;
        
        UsernameLabel.Text = _sessionService.NomeLogin ?? "Ospite";

        AnnoSelezionato = DateTime.Now.Year;
	}

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadStats();
    }

    private async Task LoadStats()
    {
        var stats = await _statsService.GetStatsAsync();
        if (stats != null)
        {
            UserLevel = stats.UserLevel;
            KpiGenerali = stats.KpiGenerali;
            _storicoCompleto = stats.StoricoMensile ?? new List<StoricoMensile>();

            UpdateListPerYear();
        }
    }

    // --- LOGICA CAMBIO ANNO ---
    private void OnPrevYearClicked(object sender, EventArgs e)
    {
        AnnoSelezionato--;
        UpdateListPerYear();
    }

    private void OnNextYearClicked(object sender, EventArgs e)
    {
        AnnoSelezionato++;
        UpdateListPerYear();
    }

    private void UpdateListPerYear()
    {
        var datiCompleti = _storicoCompleto;

        StoricoVisualizzato.Clear();

        // "Tabella di Conversione" temporanea
        var mesiStandard = new List<(string ChiaveDb, string NomeDisplay)>
        {
            ("Jan", "Gennaio"),
            ("Feb", "Febbraio"),
            ("Mar", "Marzo"),
            ("Apr", "Aprile"),
            ("May", "Maggio"),
            ("Jun", "Giugno"),
            ("Jul", "Luglio"),
            ("Aug", "Agosto"),
            ("Sep", "Settembre"),
            ("Oct", "Ottobre"),
            ("Nov", "Novembre"),
            ("Dec", "Dicembre")
        };

        foreach (var (chiaveDb, nomeDisplay) in mesiStandard)
        {
            var datiMese = datiCompleti.FirstOrDefault(x => 
                x.Anno == AnnoSelezionato && 
                !string.IsNullOrEmpty(x.Periodo) && 
                x.Periodo.StartsWith(chiaveDb, StringComparison.OrdinalIgnoreCase));

            if (datiMese != null)
            {
                StoricoVisualizzato.Add(new StoricoMensile
                {
                    Periodo = nomeDisplay,
                    Anno = AnnoSelezionato,
                    LibriLetti = datiMese.LibriLetti,
                    PagineLette = datiMese.PagineLette,
                    RecensioniFatte = datiMese.RecensioniFatte,
                });
            }
            else
            {
                StoricoVisualizzato.Add(new StoricoMensile
                {
                    Periodo = nomeDisplay,
                    Anno = AnnoSelezionato,
                    LibriLetti = 0,
                    PagineLette = 0,
                    RecensioniFatte = 0,
                });
            }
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


    // --- HOVER FRECCIE ANNO
    private void OnArrowPointerEntered(object sender, PointerEventArgs e)
    {
        if (sender is Label label)
        {
            label.TextColor = Color.FromArgb("#6C63FF"); 
        }
    }
    private void OnArrowPointerExited(object sender, PointerEventArgs e)
    {
        if (sender is Label label)
        {
            label.TextColor = Colors.Black;
        }
    }
}