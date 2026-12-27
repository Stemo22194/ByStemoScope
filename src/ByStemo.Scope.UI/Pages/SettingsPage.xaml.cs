using System;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
using ByStemo.Scope.Services;
using ByStemo.Scope.UI.Models;
using Microsoft.Win32;
using Serilog;

namespace ByStemo.Scope.UI.Pages;

public partial class SettingsPage : Page
{
    private readonly AppSettings _settings;

    public SettingsPage()
    {
        InitializeComponent();
        _settings = App.Services.GetRequiredService<AppSettings>();
        Models.Documents = new[] { "Preventivo", "Brief", "Riepilogo" };
        Models.Renderer = () =>
        {
            // The sample shows what is written in the fields, saved or not.
            var studio = new AppSettings { VatPercent = 22 };
            ReadCompany(studio);
            var (pdf, theme) = (App.Services.GetRequiredService<PdfService>(), ThemeManager.CurrentTheme);
            var kinds = new[] { DocumentKind.Quote, DocumentKind.Brief, DocumentKind.Recap };
            return (model, document) => pdf.Pages(kinds[document], SampleProject.Create(), studio, model, theme)[0];
        };
        Loaded += (_, _) =>
        {
            LoadSettings();
            ThemeManager.ThemeChanged += UpdateThemeButtons;
        };
        Unloaded += (_, _) => ThemeManager.ThemeChanged -= UpdateThemeButtons;
    }

    private void LoadSettings()
    {
        CompanyNameBox.Text = _settings.CompanyName;
        CompanyEmailBox.Text = _settings.CompanyEmail ?? string.Empty;
        CompanyPhoneBox.Text = _settings.CompanyPhone ?? string.Empty;
        CompanyVatBox.Text = _settings.CompanyVat ?? string.Empty;
        CompanyAddressBox.Text = _settings.CompanyAddress ?? string.Empty;
        CompanyWebsiteBox.Text = _settings.CompanyWebsite ?? string.Empty;
        LogoBox.Text = _settings.CompanyLogoPath ?? string.Empty;
        ShowModels(_settings.DocumentModel);

        HourlyRateBox.Text = _settings.HourlyRate.ToString();
        MinMarginBox.Text = _settings.MinimumMarginPercent.ToString();
        MaxDiscountBox.Text = _settings.MaxDiscountPercent.ToString();
        HostingBox.Text = _settings.HostingCostAnnual.ToString();
        DomainBox.Text = _settings.DomainCost.ToString();
        MaintenanceBox.Text = _settings.MaintenanceCostYear1.ToString();

        VatBox.Text = _settings.VatPercent == 0 ? string.Empty : _settings.VatPercent.ToString("0.##");
        ValidityBox.Text = _settings.QuoteValidityDays.ToString();
        TermsBox.Text = _settings.QuoteTerms ?? string.Empty;

        MailUrlBox.Text = _settings.MailflareUrl ?? string.Empty;
        MailKeyBox.Password = _settings.MailflareKey ?? string.Empty;
        MailFromBox.Text = _settings.MailFrom ?? string.Empty;
        MailboxBox.Text = _settings.MailflareMailbox ?? string.Empty;
        MailSubjectBox.Text = _settings.MailSubject;
        MailTextBox.Text = _settings.MailText;
        MailTestStatus.Text = string.Empty;

        BackupDaysBox.Text = _settings.BackupFrequencyDays.ToString();
        BackupCountBox.Text = _settings.BackupRetentionCount.ToString();
        BackupPathBox.Text = _settings.BackupPath;
        ShowLastBackup();

        SaveStatus.Text = string.Empty;
        SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-text-muted");
        UpdateThemeButtons();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(HourlyRateBox.Text, out var hourly) || hourly <= 0 ||
            !decimal.TryParse(MinMarginBox.Text, out var minMargin) || minMargin < 0 || minMargin > 100 ||
            !decimal.TryParse(MaxDiscountBox.Text, out var maxDiscount) || maxDiscount < 0 || maxDiscount > 100 ||
            !decimal.TryParse(HostingBox.Text, out var hosting) || hosting < 0 ||
            !decimal.TryParse(DomainBox.Text, out var domain) || domain < 0 ||
            !decimal.TryParse(MaintenanceBox.Text, out var maintenance) || maintenance < 0 ||
            !decimal.TryParse(string.IsNullOrWhiteSpace(VatBox.Text) ? "0" : VatBox.Text, out var vat) || vat < 0 || vat > 100 ||
            !int.TryParse(ValidityBox.Text, out var validity) || validity < 1 || validity > 365 ||
            !int.TryParse(BackupDaysBox.Text, out var backupDays) || backupDays < 1 || backupDays > 365 ||
            !int.TryParse(BackupCountBox.Text, out var backupCount) || backupCount < 1 || backupCount > 100)
        {
            SaveStatus.Text = "Controlla i valori numerici inseriti.";
            SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-danger");
            return;
        }

        if (MailProblem() is { } problem)
        {
            SaveStatus.Text = problem;
            SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-danger");
            return;
        }

        var backupPath = BackupPathBox.Text.Trim();
        if (backupPath.Length > 0 && !Directory.Exists(backupPath))
        {
            SaveStatus.Text = "La cartella dei backup non esiste.";
            SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-danger");
            return;
        }

        _settings.BackupFrequencyDays = backupDays;
        _settings.BackupRetentionCount = backupCount;
        _settings.BackupPath = backupPath;

        ReadCompany(_settings);
        _settings.DocumentModel = Models.Selected.Id;

        _settings.HourlyRate = hourly;
        _settings.MinimumMarginPercent = minMargin;
        _settings.MaxDiscountPercent = maxDiscount;
        _settings.HostingCostAnnual = hosting;
        _settings.DomainCost = domain;
        _settings.MaintenanceCostYear1 = maintenance;

        _settings.VatPercent = vat;
        _settings.QuoteValidityDays = validity;
        _settings.QuoteTerms = TermsBox.Text.Trim();

        ReadMail(_settings);

        try
        {
            SettingsStore.Save(App.Services.GetRequiredService<DatabaseInitializer>(), _settings);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Salvataggio delle impostazioni non riuscito");
            SaveStatus.Text = "Salvataggio non riuscito. Riprova.";
            SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-danger");
            return;
        }

        ShowLastBackup();
        ShowModels(_settings.DocumentModel);
        SaveStatus.Text = "Impostazioni salvate.";
        SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-success");
    }

    private void ReadCompany(AppSettings settings)
    {
        settings.CompanyName = CompanyNameBox.Text.Trim();
        settings.CompanyEmail = CompanyEmailBox.Text.Trim();
        settings.CompanyPhone = CompanyPhoneBox.Text.Trim();
        settings.CompanyVat = CompanyVatBox.Text.Trim();
        settings.CompanyAddress = CompanyAddressBox.Text.Trim();
        settings.CompanyWebsite = CompanyWebsiteBox.Text.Trim();
        settings.CompanyLogoPath = LogoBox.Text.Length == 0 ? null : LogoBox.Text;
    }

    private void ShowModels(string? selected)
    {
        NoLogoButton.IsEnabled = LogoBox.Text.Length > 0;
        Models.Show(App.Services.GetRequiredService<ModelLibrary>(), _settings.CompanyName, selected);
    }

    private void NoLogo_Click(object sender, RoutedEventArgs e)
    {
        LogoBox.Text = string.Empty;
        NoLogoButton.IsEnabled = false;
    }

    private void Logo_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog { Title = "Scegli il logo", Filter = "Immagini|*.png;*.jpg;*.jpeg;*.svg" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        LogoBox.Text = dialog.FileName;
        NoLogoButton.IsEnabled = true;
    }

    // Empty fields are fine: email is optional.
    private string? MailProblem()
    {
        if (!string.IsNullOrWhiteSpace(MailUrlBox.Text) && MailService.ServerAddress(MailUrlBox.Text) == null)
            return "L'indirizzo di Mailflare non è valido: deve iniziare con https://.";
        if (!string.IsNullOrWhiteSpace(MailFromBox.Text) && !MailService.IsEmail(MailFromBox.Text.Trim()))
            return "Il mittente non è un indirizzo email valido.";
        return null;
    }

    private void ReadMail(AppSettings settings)
    {
        settings.MailflareUrl = MailUrlBox.Text.Trim();
        settings.MailflareKey = MailKeyBox.Password.Trim();
        settings.MailFrom = MailFromBox.Text.Trim();
        settings.MailflareMailbox = MailboxBox.Text.Trim();
        settings.MailSubject = string.IsNullOrWhiteSpace(MailSubjectBox.Text) ? AppSettings.DefaultMailSubject : MailSubjectBox.Text.Trim();
        settings.MailText = string.IsNullOrWhiteSpace(MailTextBox.Text) ? AppSettings.DefaultMailText : MailTextBox.Text.Trim();
    }

    // Uses what is written in the fields, saved or not.
    private async void MailTest_Click(object sender, RoutedEventArgs e)
    {
        void Show(string text, string color)
        {
            MailTestStatus.Text = text;
            MailTestStatus.SetResourceReference(TextBlock.ForegroundProperty, color);
        }

        var settings = new AppSettings();
        ReadMail(settings);
        if (MailProblem() != null || !MailService.IsConfigured(settings))
        {
            Show(MailProblem() ?? "Compila indirizzo, chiave, mittente e casella.", "color-danger");
            return;
        }

        MailTestButton.IsEnabled = false;
        Show("Invio in corso…", "color-text-muted");
        try
        {
            await App.Services.GetRequiredService<MailService>().SendAsync(settings, settings.MailFrom!,
                "Prova di ByStemo Scope", "Il collegamento funziona: da qui puoi inviare i preventivi ai clienti.");
            Show($"Prova inviata a {settings.MailFrom}. Ricordati di salvare.", "color-success");
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Email di prova non inviata");
            Show(ex is MailException ? ex.Message : "Invio non riuscito. Riprova.", "color-danger");
        }
        finally
        {
            MailTestButton.IsEnabled = true;
        }
    }

    private void ShowLastBackup()
    {
        var last = BackupService.LastBackup(_settings);
        BackupInfo.Text = last == null ? "Nessuna copia dei dati ancora" : $"Ultima copia: {last:dd/MM/yyyy HH:mm}";
    }

    private void BrowseBackup_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Cartella dei backup" };
        if (dialog.ShowDialog(Window.GetWindow(this)) == true)
            BackupPathBox.Text = dialog.FolderName;
    }

    private void BackupNow_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            BackupService.Create(App.Services.GetRequiredService<DatabaseInitializer>(), _settings);
            ShowLastBackup();
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Backup non riuscito");
            BackupInfo.Text = "Copia non riuscita. Controlla la cartella e riprova.";
        }
    }

    private void Restore_Click(object sender, RoutedEventArgs e)
    {
        var folder = BackupService.FolderFor(_settings);
        var dialog = new OpenFileDialog
        {
            Title = "Scegli il backup da ripristinare",
            Filter = "Backup di ByStemo Scope|*.db",
            InitialDirectory = Directory.Exists(folder) ? folder : AppPaths.DataFolder
        };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;

        var date = File.GetLastWriteTime(dialog.FileName);
        if (MessageBox.Show($"Sostituire tutti i dati attuali con la copia del {date:dd/MM/yyyy HH:mm}?\n\nPrima viene salvata una copia dei dati di adesso.",
                "Conferma ripristino", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes)
            return;
        RestoreFrom(dialog.FileName);
    }

    private void RestoreFrom(string file)
    {
        try
        {
            var db = App.Services.GetRequiredService<DatabaseInitializer>();
            BackupService.Restore(db, _settings, file);
            SettingsStore.Reload(db, _settings);
            LoadSettings();
            SaveStatus.Text = "Dati ripristinati.";
            SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-success");
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Ripristino non riuscito");
            SaveStatus.Text = ex is InvalidDataException ? ex.Message : "Ripristino non riuscito. Riprova.";
            SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-danger");
        }
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        LoadSettings();
        SaveStatus.Text = "Modifiche annullate.";
        SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-text-muted");
    }

    private void ThemeChoice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string theme && ThemeManager.Apply(theme))
            UpdateThemeButtons();
    }

    private void UpdateThemeButtons()
    {
        var theme = ThemeManager.CurrentTheme;
        ThemeInfo.Text = $"Tema attivo: {ThemeName(theme)}";

        SetThemeButton(ThemeCore, theme == "core");
        SetThemeButton(ThemeDynamic, theme == "dynamic");
        SetThemeButton(ThemeSignature, theme == "signature");
    }

    private static void SetThemeButton(Button button, bool selected)
    {
        button.SetResourceReference(BackgroundProperty, selected ? "color-accent-soft" : "color-surface");
        button.SetResourceReference(Control.BorderBrushProperty, selected ? "color-accent" : "color-border");
    }

    private static string ThemeName(string theme) => theme switch
    {
        "dynamic" => "Dynamic",
        "signature" => "Signature",
        _ => "Core"
    };

}
