using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;
using ByStemo.Scope.UI.ViewModels;
using ByStemo.Scope.UI.Windows;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace ByStemo.Scope.UI.Pages;

public partial class CatalogPage : Page
{
    private sealed record Filter(string Label, Func<Feature, bool> Matches)
    {
        public override string ToString() => Label;
    }

    private readonly FeatureRepository _repo;
    private List<Feature> _all = new();

    public CatalogPage()
    {
        InitializeComponent();
        _repo = new FeatureRepository(App.Services.GetRequiredService<DatabaseInitializer>());

        FilterCombo.ItemsSource = new List<Filter> { new("Tutto il catalogo", f => f.IsActive) }
            .Concat(Enum.GetValues<ProjectType>().Where(t => t != ProjectType.Custom)
                .Select(t => new Filter(Labels.For(t), f => f.IsActive && f.ProjectType == t)))
            .Append(new("Per tutti i tipi", f => f.IsActive && f.ProjectType == null))
            .Append(new("Rimosse", f => !f.IsActive))
            .ToList();
        FilterCombo.SelectedIndex = 0;

        Loaded += async (_, _) => await RunAsync(() => Task.CompletedTask);
    }

    // Applies a change, then reads the catalogue again.
    private async Task RunAsync(Func<Task> change)
    {
        try
        {
            await change();
            _all = await _repo.GetAllAsync(activeOnly: false);
            ApplyFilter();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Modifica del catalogo non riuscita");
            MessageBox.Show("Non è stato possibile aggiornare il catalogo. Riprova.", "ByStemo Scope", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }

    private void ApplyFilter()
    {
        // Selection events fire while the page is still being built.
        if (!IsInitialized || FilterCombo.SelectedItem is not Filter filter)
            return;

        var search = SearchBox.Text.Trim();
        var items = _all.Where(f => filter.Matches(f) &&
                (f.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase) ||
                 (f.Description ?? string.Empty).Contains(search, StringComparison.CurrentCultureIgnoreCase)))
            .Select(f => new CatalogItem(f)).ToList();

        FeaturesGrid.ItemsSource = items;
        CountText.Text = items.Count == 1 ? "1 funzionalità" : $"{items.Count} funzionalità";
        NoResults.Visibility = items.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    private void Search_Changed(object sender, TextChangedEventArgs e) => ApplyFilter();

    private void Filter_Changed(object sender, SelectionChangedEventArgs e) => ApplyFilter();

    private async void Add_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new FeatureDialog(null) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            await RunAsync(() => _repo.InsertAsync(dialog.Result!));
    }

    private async void Edit_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { DataContext: CatalogItem item }) return;
        var dialog = new FeatureDialog(null, item.Feature) { Owner = Window.GetWindow(this) };
        if (dialog.ShowDialog() == true)
            await RunAsync(() => _repo.UpdateAsync(dialog.Result!));
    }

    // No confirmation: it can be put back from the "Rimosse" list.
    private async void Remove_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: CatalogItem item })
            await RunAsync(() => _repo.RemoveAsync(item.Feature));
    }

    private async void Restore_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: CatalogItem item })
            await RunAsync(() => _repo.RestoreAsync(item.Feature.Id));
    }
}
