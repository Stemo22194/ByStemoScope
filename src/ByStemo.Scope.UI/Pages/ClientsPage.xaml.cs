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
        CountText.Text = $"{filtered.Count} cliente{(filtered.Count == 1 ? "" : "i")}";
        EmptyState.Visibility = filtered.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private async void AddClient_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new ClientDialog();
        if (dialog.ShowDialog() == true)
            await LoadDataAsync();
    }
}


