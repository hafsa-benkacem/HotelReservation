using System.Windows;
using Hotel.Admin.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Admin.Views;

public partial class LoginWindow : Window
{
    private readonly LoginViewModel _viewModel;

    public LoginWindow(LoginViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        _viewModel.LoginSuccess += OnLoginSuccess;
    }

    private void TxtPassword_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (DataContext is LoginViewModel vm)
        {
            vm.Password = TxtPassword.Password;
        }
    }

    private void OnLoginSuccess(Services.StaffLoginResult result)
    {
        // Ouverture de la fenêtre principale
        var mainWin = ((App)Application.Current).ServiceProvider.GetRequiredService<MainWindow>();
        Application.Current.MainWindow = mainWin;
        mainWin.Show();

        // Fermeture de la fenêtre de connexion
        _viewModel.LoginSuccess -= OnLoginSuccess;
        Close();
    }
}
