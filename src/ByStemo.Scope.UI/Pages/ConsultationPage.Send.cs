using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data.Repositories;
using ByStemo.Scope.Services;
using Microsoft.Extensions.DependencyInjection;
using Serilog;

namespace ByStemo.Scope.UI.Pages;

/// <summary>One button: creates the quote and emails it to the client.</summary>
public partial class ConsultationPage
{
    // Time to take back a click made by mistake: an email cannot be recalled.
    private const int SecondsToCancel = 5;

    private CancellationTokenSource? _sendCountdown;
    private bool _isSending;

    private async void SendQuote_Click(object sender, RoutedEventArgs e)
    {
        if (_sendCountdown != null)
        {
            _sendCountdown.Cancel();
            return;
        }
        if (_isSending || !_isLoaded)
            return;

        _isSending = true;
        try
        {
            await SendQuoteAsync();
        }
        catch (OperationCanceledException)
        {
            ShowSendHint("Invio annullato.");
        }
        catch (MailException ex)
        {
            Log.Warning(ex, "Preventivo non inviato");
            ShowSendHint(ex.Message, isProblem: true);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Preventivo non inviato");
            ShowSendHint("Non è stato possibile inviare il preventivo. Riprova.", isProblem: true);
        }
        finally
        {
            _isSending = false;
            SendButton.IsEnabled = true;
            SendButton.Content = "Invia preventivo";
        }
    }

    private async Task SendQuoteAsync()
    {
        RequirePricedFeatures();
        if (!MailService.IsConfigured(_settings))
            throw new MailException("Collega Mailflare in Impostazioni, riquadro Email.");

        // The address may have been added or corrected since the page was opened.
        await ReloadClientAsync();
        if (!MailService.IsEmail(_client.Email))
        {
            new Windows.ClientDialog(_client) { Owner = Window.GetWindow(this) }.ShowDialog();
            await ReloadClientAsync();
            if (!MailService.IsEmail(_client.Email))
                throw new MailException("Manca l'email del cliente.");
        }

        var to = _client.Email!;
        var quote = await StoreQuoteAsync();
        await CountDownAsync(quote.SentAt is { } before
            ? $"Già inviato il {Moment(before)}. Nuovo invio a {to}."
            : $"Preventivo v{quote.Version} in partenza per {to}.");

        // Anything edited during the countdown goes into the document as well.
        SendButton.IsEnabled = false;
        SendButton.Content = "Invio in corso…";
        RequirePricedFeatures();
        quote = await StoreQuoteAsync();
        var project = BuildDocument();
        await App.Services.GetRequiredService<MailService>().SendAsync(_settings, to,
            MailService.Fill(_settings.MailSubject, project, _settings),
            MailService.Fill(_settings.MailText, project, _settings), quote.PdfPath);
        Log.Information("Preventivo {Id} inviato", quote.Id);

        // The email has left: a problem from here on must not look like a failed send.
        ShowSendHint($"Preventivo v{quote.Version} inviato a {to}.");
        try
        {
            await new QuoteRepository(_db).MarkSentAsync(quote.Id, to);
            if (project.Status == ProjectStatus.Draft)
            {
                if (IsLoaded) StatusCombo.SelectedItem = ProjectStatus.Proposed;
                else await _projectRepo.UpdateStatusAsync(_projectId, ProjectStatus.Proposed);
            }
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Invio riuscito ma non registrato");
            ShowSendHint($"Preventivo inviato a {to}, ma l'invio non è stato registrato nel progetto.", isProblem: true);
        }
    }

    private void RequirePricedFeatures()
    {
        if (_estimation.PriceLines(BuildProject(), _settings).Count == 0)
            throw new MailException("Scegli almeno una funzionalità per creare il preventivo.");
    }

    private async Task ReloadClientAsync()
        => _client = await new ClientRepository(_db).GetByIdAsync(_client.Id) ?? _client;

    private async Task<Quote> StoreQuoteAsync()
    {
        await WaitForSaveAsync();
        await SaveAsync();
        if (_projectId == 0)
            throw new InvalidOperationException("Consulenza non salvata");

        var project = BuildDocument();
        // Sending makes a draft a proposal; doing it later would turn the same quote into another version.
        if (project.Status == ProjectStatus.Draft)
            project.Status = ProjectStatus.Proposed;
        return await DocumentArchive.CreateAsync(DocumentKind.Quote, _db, _pdf, project, _settings, _models.Get(_settings.DocumentModel), ThemeManager.CurrentTheme);
    }

    private async Task CountDownAsync(string message)
    {
        if (!IsLoaded)
            throw new OperationCanceledException();
        ShowSendHint(message);
        using var countdown = _sendCountdown = new CancellationTokenSource();
        try
        {
            for (var left = SecondsToCancel; left > 0; left--)
            {
                SendButton.Content = $"Annulla invio ({left})";
                await Task.Delay(1000, countdown.Token);
            }
        }
        finally
        {
            _sendCountdown = null;
        }
    }

    private async Task ShowLastSentAsync()
    {
        if (_projectId == 0)
            return;
        var sent = (await new QuoteRepository(_db).GetByProjectAsync(_projectId))
            .Where(quote => quote.Kind == DocumentKind.Quote && quote.SentAt != null)
            .MaxBy(quote => quote.SentAt);
        if (sent != null)
            ShowSendHint($"Preventivo v{sent.Version} inviato il {Moment(sent.SentAt!.Value)} a {sent.SentTo}.");
    }

    private static string Moment(DateTime utc) => $"{utc.ToLocalTime():dd/MM/yyyy} alle {utc.ToLocalTime():HH:mm}";

    private void ShowSendHint(string text, bool isProblem = false)
    {
        SendHint.Text = text;
        SendHint.FontWeight = isProblem ? FontWeights.SemiBold : FontWeights.Normal;
        SendHint.Visibility = Visibility.Visible;
    }
}
