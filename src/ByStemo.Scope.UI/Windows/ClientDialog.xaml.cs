using System.Text.RegularExpressions;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;

namespace ByStemo.Scope.UI.Windows;

public partial class ClientDialog : Window
{
    public ClientDialog()
    {
        InitializeComponent();
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        ErrorText.Text = string.Empty;
        ErrorText.Visibility = Visibility.Collapsed;

        if (string.IsNullOrWhiteSpace(CompanyNameBox.Text))
        {
            ShowError("Il nome azienda è obbligatorio.");
            CompanyNameBox.Focus();
            return;
        }

        var email = EmailBox.Text.Trim();
        if (!string.IsNullOrWhiteSpace(email) && !Regex.IsMatch(email, @"^[^@\s]+@[^@\s]+\.[^@\s]+$"))
        {
            ShowError("Inserisci un indirizzo email valido.");
            EmailBox.Focus();
            return;
        }

        var client = new Client
        {
            CompanyName = CompanyNameBox.Text.Trim(),
            ContactName = ContactNameBox.Text.Trim(),
            Email = email,
            Phone = PhoneBox.Text.Trim(),
            Sector = SectorBox.Text.Trim(),
            WebsiteUrl = WebsiteBox.Text.Trim(),
            Notes = NotesBox.Text.Trim()
        };

        try
        {
            var db = App.Services.GetRequiredService<DatabaseInitializer>();
            var repo = new ClientRepository(db);
            await repo.InsertAsync(client);
            DialogResult = true;
            Close();
        }
        catch
        {
            ShowError("Salvataggio non riuscito. Riprova.");
        }
    }

    private void ShowError(string message)
    {
        ErrorText.Text = message;
        ErrorText.Visibility = Visibility.Visible;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}

