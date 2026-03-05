using GoodReads.Services;
using System.Text.RegularExpressions;

namespace GoodReads.Views;

public partial class LoginPage : ContentPage
{
    private readonly AuthService _authService;
    private readonly SessionService _sessionService;

    private bool _isPasswordVisible = false;

    private string _tempEmail = "";
    private string _tempOtp = "";

    private static readonly Regex _passwordRegex = new Regex(@"^(?=.*[A-Z])(?=.*\d)(?=.*[\W_]).{8,}$");
    

    public LoginPage(AuthService authService, SessionService sessionService)
    {
        InitializeComponent();
        _authService = authService;
        _sessionService = sessionService;
    }

    // --- CONTROLLO LOGIN
    private async void OnLoginClicked(object sender, EventArgs e)
    {
        ErrorLogin.Opacity = 0;
        
        string username = UsernameEntry.Text;
        string password = PasswordEntry.Text;

        if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
        {
            ErrorLogin.Text = "Errore: inserisci tutti i campi";
            ErrorLogin.Opacity = 1;
            return;
        }

        ((Button)sender).IsEnabled = false;

        var result = await _authService.LoginAsync(username, password);

        ((Button)sender).IsEnabled = true;

        if (result != null && result.Token != null && result.Username != null)
        {
            _sessionService.IniziaSessione(result.Username, result.Token, result.ReviewCount, result.BookCount, result.PageCount);
            await Shell.Current.GoToAsync("//HomePage");
        }
        else 
        {
            ErrorLogin.Text = "Errore: Username o Password errati";
            ErrorLogin.Opacity = 1;
            PasswordEntry.Text = string.Empty;
            UsernameEntry.Text = string.Empty;
        }
    }

    // --- CAMBIO ICONA OCCHIO
    private void OnEyeIconClicked(object sender, EventArgs e)
    {
        var labelClicked = (Label)sender;

        // --- CASO 1: Siamo nel LOGIN normale
        if (labelClicked == EyeIcon)
        {
            _isPasswordVisible = !_isPasswordVisible;
            PasswordEntry.IsPassword = !_isPasswordVisible;
            if (_isPasswordVisible)
            {
                EyeIcon.Text = "\uf070"; 
            }
            else
            {
                EyeIcon.Text = "\uf06e"; 
            }
        }
        // --- CASO 2: Siamo nella MODALE DI RECUPERO
        else if (labelClicked == EyeIconRecupero)
        {
            bool isNowVisible = RecNewPassEntry.IsPassword;
            RecNewPassEntry.IsPassword = !isNowVisible;
            RecConfirmPassEntry.IsPassword = !isNowVisible;
            if (!isNowVisible)
            {
                EyeIconRecupero.Text = "\uf06e"; 
            }
            else
            {
                EyeIconRecupero.Text = "\uf070"; 
                
            }
        }
    }

    // --- APERTURA MODALE RECUPERO PASSWORD
    private void OnOpenModalRecuperoClicked(object sender, EventArgs e)
    {
        RecStep1.IsVisible = true;
        RecStep2.IsVisible = false;
        RecStep3.IsVisible = false;

        RecEmailEntry.Text = "";
        OtpDigit1.Text = ""; OtpDigit2.Text = ""; OtpDigit3.Text = ""; OtpDigit4.Text = "";
        RecNewPassEntry.Text = "";
        RecConfirmPassEntry.Text = "";

        ModalRecoveryOverlay.IsVisible = true;
    }
    // --- CHIUSURA MODALE RECUPERO PASSWORD
    private void OnCloseModalRecuperoClicked(object sender, EventArgs e)
    {
        ModalRecoveryOverlay.IsVisible = false;
        LabelErrorStep1.Opacity = 0;
        LabelErrorStep2.Opacity = 0;
        LabelErrorStep3.Opacity = 0;
    }

    // --- INVIA EMAIL 
    private async void OnSendCodeClicked(object sender, EventArgs e)
    {
        ((Button)sender).IsEnabled = false;

        LabelErrorStep1.Opacity = 0;

        var email = RecEmailEntry.Text?.Trim();
        if (string.IsNullOrWhiteSpace(email)) 
        {
            LabelErrorStep1.Text = "Inserisci un indirizzo email";
            LabelErrorStep1.Opacity = 1;
            return;
        }

        string result = await _authService.RequestOtpAsync(email);
        if (result == "OK")
        {
            // CASO SUCCESSO
            _tempEmail = email;
            LabelEmailSend.Text = $"È stato inviato un codice a: \n{_tempEmail}";

            RecStep1.IsVisible = false;
            RecStep2.IsVisible = true;
            
            OtpDigit1.Focus();
        }
        else if (result == "NOT_FOUND")
        {
            LabelErrorStep1.Text = "Utente non registrato";
            LabelErrorStep1.Opacity = 1;
            RecEmailEntry.Text = "";
            RecEmailEntry.Focus(); 
        }
        else
        {
            LabelErrorStep1.Text = "Errore di connessione. Riprova più tardi.";
            LabelErrorStep1.Opacity = 1;
        }

        ((Button)sender).IsEnabled = true;
    }

    // --- GESTIONE OTP
    private void OnOtpDigitChanged(object sender, TextChangedEventArgs e)
    {
        if (sender is Entry entry && entry.Text?.Length == 1)
        {
            if (entry == OtpDigit1) 
            { 
                OtpDigit2.Focus();
            }
            else if (entry == OtpDigit2) 
            {
                OtpDigit3.Focus();
            }
            else if (entry == OtpDigit3) 
            {
                OtpDigit4.Focus();
            }
            else if (entry == OtpDigit4) 
            {
                entry.Unfocus();
            }
        }
    }


    // --- VERIFICA CODICE
    private async void OnVerifyCodeClicked(object sender, EventArgs e)
    {
        LabelErrorStep2.Opacity = 0;
        string otp = $"{OtpDigit1.Text}{OtpDigit2.Text}{OtpDigit3.Text}{OtpDigit4.Text}";

        if (string.IsNullOrWhiteSpace(otp) || otp.Length != 4)
        {
            LabelErrorStep2.Text = "Inserisci tutte le 4 cifre";
            LabelErrorStep2.Opacity = 1;
            return;
        }

        if (!int.TryParse(otp, out _))
        {
            LabelErrorStep2.Text = "Il codice deve contenere solo numeri";
            LabelErrorStep2.Opacity = 1;
            return;
        }

        bool valid = await _authService.VerifyOtpAsync(_tempEmail, otp);
        if (valid)
        {
            _tempOtp = otp;
            RecStep2.IsVisible = false;
            RecStep3.IsVisible = true;
        }
        else
        {
            LabelErrorStep2.Text = "Codice non valido o scaduto";
            LabelErrorStep2.Opacity = 1;
            OtpDigit1.Text = ""; OtpDigit2.Text = ""; OtpDigit3.Text = ""; OtpDigit4.Text = "";
            OtpDigit1.Focus();
        }
    }


    // --- CONTROLLO LIVE PASSWORD
    private void OnNewPassTextChanged(object sender, TextChangedEventArgs e)
    {
        string input = e.NewTextValue ?? "";
        if (string.IsNullOrEmpty(input))
        {
            LabelPassRequirements.Opacity = 0;
            return;
        }
        if (_passwordRegex.IsMatch(input))
        {
            LabelPassRequirements.Opacity = 0;
        }
        else
        {
            LabelPassRequirements.Opacity = 1;
        }
    }
    // --- RESET PASSWORD
    private async void OnResetFinalClicked(object sender, EventArgs e)
    {
        LabelPassRequirements.Opacity = 0;
        LabelErrorStep3.Opacity = 0;

        var p1 = RecNewPassEntry.Text ?? "";
        var p2 = RecConfirmPassEntry.Text ?? "";

        if (!_passwordRegex.IsMatch(p1))
        {
            LabelPassRequirements.Opacity = 1;
            RecNewPassEntry.Focus();
            return;
        }

        if (string.IsNullOrWhiteSpace(p1) || p1 != p2)
        {
            LabelErrorStep3.Text = "Le password non coincidono o sono vuote";
            LabelErrorStep3.Opacity = 1;
            return;
        }

        bool changed = await _authService.ResetPasswordAsync(_tempEmail, _tempOtp, p1);
        if (changed)
        {
            SuccessRecoveryPopup.IsVisible = true;
            OnCloseModalRecuperoClicked(this, EventArgs.Empty);
        }
        else
        {
            LabelErrorStep3.Text = "Errore server. Riprova.";
            LabelErrorStep3.Opacity = 1;
        }
    }


    // --- CAMBIO PAGINA -> REGISTRAZIONE 
    private async void OnRegisterLinkTapped(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync(nameof(RegisterPage));
        ErrorLogin.Opacity = 0;
        UsernameEntry.Text = string.Empty;
        PasswordEntry.Text = string.Empty;
    }

    // --- HOVER ACCEDI
    private void OnLoginBtnHoverEnter(object sender, PointerEventArgs e)
    {
        BtnAccedi.BackgroundColor = Color.FromArgb("#BF6329"); 
    }
    private void OnLoginBtnHoverExit(object sender, PointerEventArgs e)
    {
        BtnAccedi.BackgroundColor = Color.FromArgb("#D9702F");
    }

    // -- HOVER REGISTRATI
    private void OnRegisterHoverEnter(object sender, PointerEventArgs e)
    {
        LabelRegistrati.TextColor = Color.FromArgb("#E67E22"); 
    }
    private void OnRegisterHoverExit(object sender, PointerEventArgs e)
    {
        LabelRegistrati.TextColor = Colors.Black;
    }

    // -- HOVER RECUPERA PASSWORD
    private void OnRecuperaHoverEnter(object sender, PointerEventArgs e)
    {
        LabelRecuperaPass.TextColor = Color.FromArgb("#E67E22"); 
    }
    private void OnRecuperaHoverExit(object sender, PointerEventArgs e)
    {
        LabelRecuperaPass.TextColor = Colors.Black;
    }

    // --- CHIUDO MODALE RECUPERO
    private void OnCloseModalRecuperoEnter(object sender, PointerEventArgs e)
    {
        BtnCloseModal.TextColor = Color.FromArgb("#FF0000");
    }
    private void OnCloseModalRecuperoExit(object sender, PointerEventArgs e)
    {
        BtnCloseModal.TextColor = Colors.Grey;
    }

    // --- CHIUSURA POPUP SUCCESSO
    private void OnCloseSuccessRecoveryClicked(object sender, EventArgs e)
    {
        SuccessRecoveryPopup.IsVisible = false;
    }

    // -- HOVER BOTTONE VERIFICA
    private void OnButtonRecuperoHoverEnter(object sender, PointerEventArgs e)
    {
        if(sender is Button button)
        {
            button.BackgroundColor = Color.FromArgb("#BF6329");
        }
    }
    private void OnButtonRecuperoHoverExit(object sender, PointerEventArgs e)
    {
        if(sender is Button button)
        {
            button.BackgroundColor = Color.FromArgb("#D9702F");
        }
    }

    // --- HOVER RECUPERO BUON FINE 
    private void OnSuccessBtnHoverEnter(object sender, PointerEventArgs e)
    {
        BtnSuccessoRecupero.BackgroundColor = Color.FromArgb("#7D3C98");
    }

    private void OnSuccessBtnHoverExit(object sender, PointerEventArgs e)
    {
        BtnSuccessoRecupero.BackgroundColor = Color.FromArgb("#5B2C6F");
    }
}

