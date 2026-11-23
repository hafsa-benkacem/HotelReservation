using System.Windows;
using Hotel.Admin.ViewModels;
using Hotel.Admin.Views;
using Microsoft.Extensions.DependencyInjection;

namespace Hotel.Admin;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        _viewModel = viewModel;
        DataContext = _viewModel;

        Loaded += MainWindow_Loaded;
        _viewModel.LogoutRequested += OnLogoutRequested;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        _viewModel.InitStaffInfo();
        await _viewModel.ChargerStatistiquesAsync();
    }

    private void OnLogoutRequested()
    {
        var loginWin = ((App)Application.Current).ServiceProvider.GetRequiredService<LoginWindow>();
        loginWin.Show();

        _viewModel.LogoutRequested -= OnLogoutRequested;
        Close();
    }
}