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

    private void BtnFillAdmin_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.Email = "admin@hotel.com";
        TxtPassword.Password = "Admin123$";
    }

    private void BtnFillEmploye_Click(object sender, RoutedEventArgs e)
    {
        _viewModel.Email = "employe@hotel.com";
        TxtPassword.Password = "Employe123$";
    }

    private void OnLoginSuccess(Services.StaffLoginResult result)
    {
        var mainWin = ((App)Application.Current).ServiceProvider.GetRequiredService<MainWindow>();
        Application.Current.MainWindow = mainWin;
        mainWin.Show();

        _viewModel.LoginSuccess -= OnLoginSuccess;
        Close();
    }
}
