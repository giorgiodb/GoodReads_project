namespace GoodReads.Views;
using GoodReads.Services;

public partial class HomePage : ContentPage
{
    private readonly SessionService _sessionService;

    public HomePage(SessionService sessionService)
    {
        InitializeComponent();
        _sessionService = sessionService;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();

        if (_sessionService.IsLoggato)
        {
            UsernameLogin.Text = _sessionService.NomeLogin;
        }
        else
        {
            UsernameLogin.Text = "Ospite";
        }
    }

    private async void OnLogoutClicked(object sender, EventArgs e)
    {
        _sessionService.TerminaSessione();
        await Shell.Current.GoToAsync("//LoginPage");
    }

    // --- HOVER LOGOUT
    private void OnLogoutHoverEnter(object sender, PointerEventArgs e)
    {
        BtnLogout.TextColor = Color.FromArgb("#E67E22");
    }
    private void OnLogoutHoverExit(object sender, PointerEventArgs e)
    {
        BtnLogout.TextColor = Colors.Black;
    }

    // --- HOVER LIBRERIA
    private void OnLibreriaHoverEnter(object sender, PointerEventArgs e)
    {
        Color hoverColor = Color.FromArgb("#5C6BC0"); 

        LblLibreriaText.TextColor = hoverColor;
        LblLibreriaIcon.TextColor = hoverColor;
    }
    private void OnLibreriaHoverExit(object sender, PointerEventArgs e)
    {
        LblLibreriaText.TextColor = Colors.White;
        LblLibreriaIcon.TextColor = Colors.White;
    }
    // --- CAMBIO PAGINA -> LIBRERIA 
    private async void OnMyBooksTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(LibraryPage));
    }


    // --- HOVER RECENSIONI
    private void OnRecensioniHoverEnter(object sender, PointerEventArgs e)
    {
        Color hoverColor = Color.FromArgb("#7E3808"); 

        LblRecensioniText.TextColor = hoverColor;
        LblRecensioniIcon.TextColor = hoverColor;
    }

    private void OnRecensioniHoverExit(object sender, PointerEventArgs e)
    {
        LblRecensioniText.TextColor = Colors.White;
        LblRecensioniIcon.TextColor = Colors.White;
    }
    // --- CAMBIO PAGINA -> RECENSIONI 
    private async void OnRecensioniClicked(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(ReviewsPage));
    }


    // --- HOVER RUBRICA
    private void OnStatsHoverEnter(object sender, PointerEventArgs e)
    {
        Color hoverColor = Color.FromArgb("#856294"); 

        LblStatsText.TextColor = hoverColor;
        LblStatsIcon.TextColor = hoverColor;
    }
    private void OnStatsHoverExit(object sender, PointerEventArgs e)
    {
        LblStatsText.TextColor = Colors.White;
        LblStatsIcon.TextColor = Colors.White;
    }
    // --- CAMBIO PAGINA -> RUBRICA 
    private async void OnStatsClicked(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(StatsPage));
    }


    // --- HOVER LIBRO PERFETTO
    private void OnLibroPerfettoHoverEnter(object sender, PointerEventArgs e)
    {
        Color hoverColor = Color.FromArgb("#D65A5A"); 

        LblLibroPerfettoText.TextColor = hoverColor;
        LblLibroPerfettoIcon.TextColor = hoverColor;
    }
    private void OnLibroPerfettoHoverExit(object sender, PointerEventArgs e)
    {
        LblLibroPerfettoText.TextColor = Colors.White;
        LblLibroPerfettoIcon.TextColor = Colors.White;
    }
    // --- CAMBIO PAGINA -> LIBROPERFETTO
    private async void OnLibroPerfettoClicked(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(PerfectBookPage));
    }
}