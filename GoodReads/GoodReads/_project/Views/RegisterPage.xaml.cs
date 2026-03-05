using GoodReads.Services;
using System.Text.RegularExpressions;

namespace GoodReads.Views;

public partial class RegisterPage : ContentPage
{
    private readonly AuthService _authService;

    private bool _isNomeValid = false;
    private bool _isCognomeValid = false;
    private bool _isUsernameValid = false;
    private bool _isEmailValid = false;
    private bool _isPasswordValid = false;
    private bool _isPasswordVisible = false;
    private bool _isPasswordConfirmValid = false;

    private readonly Color _defaultColor = Color.FromArgb("#E0E0E0");
    private readonly Color _validColor = Colors.Green;
    private readonly Color _invalidColor = Colors.Red;

    private static readonly Regex _lettersRegex = new Regex(@"^[a-zA-Z\s]+$");
    private static readonly Regex _passwordRegex = new Regex(@"^(?=.*[A-Z])(?=.*\d)(?=.*[\W_]).{8,}$");

    private const string ProviderPattern = @"(gmail|outlook|yahoo|icloud|libero|tiscali)";
    private const string ExtensionPattern = @"(com|it|net|org|eu)";
    private static readonly Regex _emailRegex = new Regex($@"^[^@\s]+@{ProviderPattern}\.{ExtensionPattern}$", RegexOptions.IgnoreCase);

    public RegisterPage(AuthService authService)
    {
        InitializeComponent(); 
        _authService = authService;
    }

    // -- VALIDAZIONE NOME
    private void OnNomeTextChanged(object sender, TextChangedEventArgs e)
    {
        string input = e.NewTextValue;

        if (string.IsNullOrEmpty(input))
        {
            NomeBorder.Stroke = _defaultColor;
            ErrorNome.Opacity = 0;
            _isNomeValid = false;
            return;
        }

        if (input.Length >= 3 && _lettersRegex.IsMatch(input))
        {
            NomeBorder.Stroke = _validColor;
            ErrorNome.Opacity = 0;
            _isNomeValid = true;
        }
        else
        {
            NomeBorder.Stroke = _invalidColor;
            ErrorNome.Opacity = 1;
            _isNomeValid = false;
        }
    }

    // -- VALIDAZIONE COGNOME
    private void OnCognomeTextChanged(object sender, TextChangedEventArgs e)
    {
        string input = e.NewTextValue;

        if (string.IsNullOrEmpty(input))
        {
            CognomeBorder.Stroke = _defaultColor;
            ErrorCognome.Opacity = 0;
            _isCognomeValid = false;
            return;
        }

        if (input.Length >= 3 && _lettersRegex.IsMatch(input))
        {
            CognomeBorder.Stroke = _validColor;
            ErrorCognome.Opacity = 0;
            _isCognomeValid = true;
        }
        else
        {
            CognomeBorder.Stroke = _invalidColor;
            ErrorCognome.Opacity = 1;
            _isCognomeValid = false;
        }
    }

    // -- VALIDAZIONE USERNAME
    private void OnUsernameTextChanged(object sender, TextChangedEventArgs e)
    {
        string input = e.NewTextValue;

        if (string.IsNullOrEmpty(input))
        {
            UsernameBorder.Stroke = _defaultColor;
            ErrorUsername.Opacity = 0;
            _isUsernameValid = false;
            return;
        }

        if (input.Length <= 15)
        {
            UsernameBorder.Stroke = _validColor;
            ErrorUsername.Opacity = 0;
            _isUsernameValid = true;
        }
        else
        {
            UsernameBorder.Stroke = _invalidColor;
            ErrorUsername.Opacity = 1;
            _isUsernameValid = false;
        }
    }

    // -- VALIDAZIONE EMAIL
    private void OnEmailTextChanged(object sender, TextChangedEventArgs e)
    {
        string input = e.NewTextValue;

        ErrorEmail.Text = "Email non valida";

        if (string.IsNullOrEmpty(input))
        {
            EmailBorder.Stroke = _defaultColor;
            ErrorEmail.Opacity = 0;
            _isEmailValid = false;
            return;
        }

        if (_emailRegex.IsMatch(input))
        {
            EmailBorder.Stroke = _validColor;
            ErrorEmail.Opacity = 0;
            _isEmailValid = true;
        }
        else
        {
            EmailBorder.Stroke = _invalidColor;
            ErrorEmail.Opacity = 1;
            _isEmailValid = false;
        }
    }

    // -- VALIDAZIONE PASSWORD
    private void OnPasswordTextChanged(object sender, TextChangedEventArgs e)
    {
        string input = e.NewTextValue;

        if (string.IsNullOrEmpty(input))
        {
            PasswordBorder.Stroke = _defaultColor;
            ErrorPassword.Opacity = 0;
            _isPasswordValid = false;
            return;
        }

        if (_passwordRegex.IsMatch(input))
        {
            PasswordBorder.Stroke = _validColor;
            ErrorPassword.Opacity = 0;
            _isPasswordValid = true;
        }
        else
        {
            PasswordBorder.Stroke = _invalidColor;
            ErrorPassword.Opacity = 1;
            _isPasswordValid = false;
        }
    }

    // -- CAMBIO ICONA OCCHIO
    private void OnEyeIconClicked(object sender, EventArgs e)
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

    // -- CONTROLLO PASSWORD
    private void OnConfirmPasswordTextChanged(object sender, TextChangedEventArgs e)
    {
        string input = e.NewTextValue;
        string passwordOriginale = PasswordEntry.Text;

        if (string.IsNullOrEmpty(input))
        {
            PasswordConfirmBorder.Stroke = _defaultColor;
            _isPasswordConfirmValid = false;
            return;
        }

        if (input == passwordOriginale)
        {
            PasswordConfirmBorder.Stroke = _validColor;
            _isPasswordConfirmValid = true;
        }
        else
        {
            PasswordConfirmBorder.Stroke = _invalidColor;
            _isPasswordConfirmValid = false;
        }
    }

    // -- CONTROLLO REGISTRAZIONE
    private async void OnRegisterClicked(object sender, EventArgs e)
    {
        if (!_isUsernameValid || !_isNomeValid || !_isCognomeValid || !_isEmailValid || !_isPasswordValid || !_isPasswordConfirmValid)
        {
            ErrorPopup.IsVisible = true;
            return;
        }

        bool emailEsiste = await _authService.CheckEmailExistAsync(EmailEntry.Text);
        if (emailEsiste)
        {
            EmailBorder.Stroke = _invalidColor;
            ErrorEmail.Text = "Utente già registrato";
            ErrorEmail.Opacity = 1;
            
            _isEmailValid = false;
            return; 
        }

        bool successo = await _authService.RegistraUtenteAsync(
            NomeEntry.Text, 
            CognomeEntry.Text,
            UsernameEntry.Text,
            EmailEntry.Text, 
            PasswordEntry.Text
        );
        
        if (successo)
        {
            SuccessPopup.IsVisible = true;
        }
    }

    // --- CHIUSURA POPUP SUCCESSO
    private async void OnClosePopupClicked(object sender, EventArgs e)
    {
        SuccessPopup.IsVisible = false;
        await Navigation.PopAsync();
    }

    // --- CHIUSURA POPUP ERRORE
    private void OnCloseErrorPopupClicked(object sender, EventArgs e)
    {
        ErrorPopup.IsVisible = false;
    }

    private async void OnAccessClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    // -- HOVER REGISTRATI
    private void OnRegisterBtnHoverEnter(object sender, PointerEventArgs e)
    {
        BtnRegistrati.BackgroundColor = Color.FromArgb("#BF6329"); 
    }
    private void OnRegisterBtnHoverExit(object sender, PointerEventArgs e)
    {
        BtnRegistrati.BackgroundColor = Color.FromArgb("#D9702F");
    }

    // -- HOVER ACCEDI
    private void OnAccediHoverEnter(object sender, PointerEventArgs e)
    {
        LabelRegistrati.TextColor = Color.FromArgb("#E67E22"); 
    }
    private void OnAccediHoverExit(object sender, PointerEventArgs e)
    {
        LabelRegistrati.TextColor = Colors.Black;
    }

    // -- HOVER CONTINUA MODALE
    private void OnContinuaToLoginHoverEnter(object sender, PointerEventArgs e)
    {
        BtnContinua.BackgroundColor = Color.FromArgb("#7D3C98"); 
    }
    private void OnContinuaToLoginHoverExit(object sender, PointerEventArgs e)
    {
        BtnContinua.BackgroundColor = Color.FromArgb("#5B2C6F");
    }

     // -- HOVER RIPROVA ERRORE MODALE
    private void OnRetryErrorHoverEnter(object sender, PointerEventArgs e)
    {
        BtnRetry.BackgroundColor = Color.FromArgb("#7D3C98"); 
    }
    private void OnRetryErrorHoverExit(object sender, PointerEventArgs e)
    {
        BtnRetry.BackgroundColor = Color.FromArgb("#5B2C6F");
    }
}