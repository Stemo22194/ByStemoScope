using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;
using ByStemo.Scope.UI.ViewModels;
using ByStemo.Scope.UI.Windows;

namespace ByStemo.Scope.UI.Pages;

public partial class ClientSelectionPage : Page
{
    private readonly DatabaseInitializer _db;
    private readonly ClientRepository _repo;
    private readonly List<ClientItem> _clients = new();
    private ClientItem? _selected;

    public ClientSelectionPage()
    {
        InitializeComponent();
        _db = App.Services.GetRequiredService<DatabaseInitializer>();
        _repo = new ClientRepository(_db);

        Loaded += async (_, _) => await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        try
        {
            var clients = await _repo.GetAllAsync();
            _clients.Clear();
            _clients.AddRange(clients.Select(c => new ClientItem(c)));

            ClientsList.ItemsSource = _clients;
            CountText.Text = _clients.Count == 1 ? "1 cliente" : $"{_clients.Count} clienti";
            EmptyState.Visibility = _clients.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

            if (_clients.Count > 0 && ClientsList.SelectedItem == null)
                ClientsList.SelectedIndex = 0;
            else
                UpdateSelection();
        }
        catch
        {
            CountText.Text = "Dati non disponibili";
            EmptyState.Visibility = Visibility.Visible;
        }
    }

    private void ClientsList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        _selected = ClientsList.SelectedItem as ClientItem;
        UpdateSelection();
    }

    private void UpdateSelection()
    {
        if (_selected == null)
        {
            SelectedName.Text = "Nessun cliente";
            SelectedDetails.Visibility = Visibility.Collapsed;
            SelectedEmpty.Visibility = Visibility.Visible;
            ContinueButton.IsEnabled = false;
            return;
        }

        SelectedDetails.Visibility = Visibility.Visible;
        SelectedEmpty.Visibility = Visibility.Collapsed;
        SelectedName.Text = _selected.CompanyName;
        DetailContact.Text = _selected.ContactDisplay;
        DetailEmail.Text = string.IsNullOrWhiteSpace(_selected.Email) ? "—" : _selected.Email;
        DetailPhone.Text = string.IsNullOrWhiteSpace(_selected.Phone) ? "—" : _selected.Phone;
        DetailSector.Text = string.IsNullOrWhiteSpace(_selected.Sector) ? "—" : _selected.Sector;
        DetailCreated.Text = _selected.CreatedText;
        ContinueButton.IsEnabled = true;
    }

    private async void NewClient_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ClientDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            await LoadDataAsync();
    }

    private void ClientsList_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (ItemsControl.ContainerFromElement(ClientsList, (DependencyObject)e.OriginalSource) is ListBoxItem)
            StartConsultation_Click(sender, e);
    }

    private void StartConsultation_Click(object sender, RoutedEventArgs e)
    {
        if (_selected == null)
        {
            MessageBox.Show("Seleziona un cliente per iniziare.", "Attenzione", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        AppServices.Navigation.Navigate(
            new ConsultationPage(_selected.Client),
            "Nuova consulenza",
            $"Consulenza per {_selected.CompanyName}");
    }
}
