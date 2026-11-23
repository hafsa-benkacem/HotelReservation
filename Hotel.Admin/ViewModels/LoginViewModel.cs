using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Hotel.Admin.Services;

namespace Hotel.Admin.ViewModels;

public partial class LoginViewModel : ObservableObject
{
    private readonly IStaffAuthService _authService;

    [ObservableProperty]
    private string _email = "admin@hotel.com";

    [ObservableProperty]
    private string _password = "";

    [ObservableProperty]
    private string? _errorMessage;

    [ObservableProperty]
    private bool _hasError;

    [ObservableProperty]
    private bool _isLoading;

    public event Action<StaffLoginResult>? LoginSuccess;

    public LoginViewModel(IStaffAuthService authService)
    {
        _authService = authService;
    }

    [RelayCommand]
    private async Task LoginAsync()
    {
        ErrorMessage = null;
        HasError = false;
        IsLoading = true;

        try
        {
            var result = await _authService.LoginAsync(Email, Password);
            if (result.Success)
            {
                LoginSuccess?.Invoke(result);
            }
            else
            {
                ErrorMessage = result.ErrorMessage;
                HasError = true;
            }
        }
        catch (Exception ex)
        {
            ErrorMessage = "Erreur de connexion à la base de données : " + ex.Message;
            HasError = true;
        }
        finally
        {
            IsLoading = false;
        }
    }
}
