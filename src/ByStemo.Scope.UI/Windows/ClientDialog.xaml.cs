using System.Text.RegularExpressions;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Data.Repositories;

namespace ByStemo.Scope.UI.Windows;

public partial class ClientDialog : Window
{
    private readonly Client? _original;

    public ClientDialog(Client? original = null)
    {
        InitializeComponent();
        _original = original;
        if (original == null)
            return;

        Title = HeadingText.Text = "Modifica cliente";
        CompanyNameBox.Text = original.CompanyName;
        ContactNameBox.Text = original.ContactName ?? string.Empty;
        SectorBox.Text = original.Sector ?? string.Empty;
        EmailBox.Text = original.Email ?? string.Empty;
        PhoneBox.Text = original.Phone ?? string.Empty;
        WebsiteBox.Text = original.WebsiteUrl ?? string.Empty;
        NotesBox.Text = original.Notes ?? string.Empty;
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
            Id = _original?.Id ?? 0,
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
            if (_original == null)
                await repo.InsertAsync(client);
            else
                await repo.UpdateAsync(client);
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

