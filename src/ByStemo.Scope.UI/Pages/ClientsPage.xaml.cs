using System;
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
using Serilog;

namespace ByStemo.Scope.UI.Pages;

public partial class ClientsPage : Page
{
    private readonly DatabaseInitializer _db;
    private readonly ClientRepository _repo;
    private readonly List<ClientItem> _all = new();

    public ClientsPage()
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
            _all.Clear();
            _all.AddRange(clients.Select(c => new ClientItem(c)));
            ApplyFilter();
        }
        catch
        {
            CountText.Text = "Dati non disponibili";
        }
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        var search = (SearchBox.Text ?? string.Empty).Trim();
        var filtered = string.IsNullOrEmpty(search)
            ? _all
            : _all.Where(c =>
                c.CompanyName.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                c.ContactDisplay.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                (c.Email?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false) ||
                (c.Phone?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false) ||
                (c.Sector?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false)).ToList();

        ClientsGrid.ItemsSource = filtered;
        CountText.Text = filtered.Count == 1 ? "1 cliente" : $"{filtered.Count} clienti";
        EmptyHint.Text = _all.Count == 0
            ? "Aggiungi il primo cliente per iniziare a costruire le consulenze."
            : "Prova con un altro termine di ricerca.";
        EmptyState.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void AddClient_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ClientDialog { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            await LoadDataAsync();
    }

    private async void EditClient_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ClientItem item }) return;
        var dialog = new ClientDialog(item.Client) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            await LoadDataAsync();
    }

    private async void DeleteClient_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: ClientItem item }) return;
        try
        {
            var projects = (await new ProjectRepository(_db).GetAllAsync()).Count(p => p.ClientId == item.Id);
            if (projects > 0)
            {
                MessageBox.Show($"{item.CompanyName} ha {(projects == 1 ? "una consulenza" : $"{projects} consulenze")}. Eliminale prima dalla dashboard.",
                    "Cliente in uso", MessageBoxButton.OK, MessageBoxImage.Information);
                return;
            }
            if (MessageBox.Show($"Eliminare {item.CompanyName}? L'operazione non è reversibile.", "Conferma eliminazione",
                    MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
                return;
            await _repo.DeleteAsync(item.Id);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Eliminazione del cliente non riuscita");
            MessageBox.Show("Non è stato possibile eliminare il cliente. Riprova.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
        await LoadDataAsync();
    }
}
