using System;
using System.IO;
using System.Linq;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using ByStemo.Scope.Core.Models;
using ByStemo.Scope.Data;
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

        HourlyRateBox.Text = _settings.HourlyRate.ToString();
        MinMarginBox.Text = _settings.MinimumMarginPercent.ToString();
        MaxDiscountBox.Text = _settings.MaxDiscountPercent.ToString();
        HostingBox.Text = _settings.HostingCostAnnual.ToString();
        DomainBox.Text = _settings.DomainCost.ToString();
        MaintenanceBox.Text = _settings.MaintenanceCostYear1.ToString();

        SelectCombo(SpeechEngineCombo, _settings.SpeechEngine);
        SelectCombo(SpeechLanguageCombo, _settings.SpeechLanguage);
        SaveAudioCheck.IsChecked = _settings.SaveAudio;
        AudioSavePathBox.Text = _settings.AudioSavePath ?? string.Empty;
        MicrophoneBox.Text = _settings.MicrophoneDevice ?? string.Empty;

        SmtpHostBox.Text = _settings.SmtpHost ?? string.Empty;
        SmtpPortBox.Text = _settings.SmtpPort.ToString();
        SmtpUserBox.Text = _settings.SmtpUser ?? string.Empty;
        SmtpFromBox.Text = _settings.SmtpFrom ?? string.Empty;
        SmtpPasswordBox.Password = _settings.SmtpPassword ?? string.Empty;

        BackupDaysBox.Text = _settings.BackupFrequencyDays.ToString();
        BackupCountBox.Text = _settings.BackupRetentionCount.ToString();
        BackupPathBox.Text = _settings.BackupPath;
        ShowLastBackup();

        SaveStatus.Text = string.Empty;
        SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-text-muted");
        UpdateThemeButtons();
    }

    private static void SelectCombo(ComboBox combo, string value)
    {
        var item = combo.Items.Cast<ComboBoxItem>().FirstOrDefault(i => (string)i.Content == value);
        combo.SelectedItem = item ?? combo.Items.Cast<ComboBoxItem>().FirstOrDefault();
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (!decimal.TryParse(HourlyRateBox.Text, out var hourly) || hourly <= 0 ||
            !decimal.TryParse(MinMarginBox.Text, out var minMargin) || minMargin < 0 || minMargin > 100 ||
            !decimal.TryParse(MaxDiscountBox.Text, out var maxDiscount) || maxDiscount < 0 || maxDiscount > 100 ||
            !decimal.TryParse(HostingBox.Text, out var hosting) || hosting < 0 ||
            !decimal.TryParse(DomainBox.Text, out var domain) || domain < 0 ||
            !decimal.TryParse(MaintenanceBox.Text, out var maintenance) || maintenance < 0 ||
            !int.TryParse(BackupDaysBox.Text, out var backupDays) || backupDays < 1 || backupDays > 365 ||
            !int.TryParse(BackupCountBox.Text, out var backupCount) || backupCount < 1 || backupCount > 100 ||
            !int.TryParse(SmtpPortBox.Text, out var port) || port < 1 || port > 65535)
        {
            SaveStatus.Text = "Controlla i valori numerici inseriti.";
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

        _settings.CompanyName = string.IsNullOrWhiteSpace(CompanyNameBox.Text)
            ? "By Stemo"
            : CompanyNameBox.Text.Trim();
        _settings.CompanyEmail = CompanyEmailBox.Text.Trim();
        _settings.CompanyPhone = CompanyPhoneBox.Text.Trim();
        _settings.CompanyVat = CompanyVatBox.Text.Trim();
        _settings.CompanyAddress = CompanyAddressBox.Text.Trim();
        _settings.CompanyWebsite = CompanyWebsiteBox.Text.Trim();

        _settings.HourlyRate = hourly;
        _settings.MinimumMarginPercent = minMargin;
        _settings.MaxDiscountPercent = maxDiscount;
        _settings.HostingCostAnnual = hosting;
        _settings.DomainCost = domain;
        _settings.MaintenanceCostYear1 = maintenance;

        _settings.SpeechEngine = (SpeechEngineCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? _settings.SpeechEngine;
        _settings.SpeechLanguage = (SpeechLanguageCombo.SelectedItem as ComboBoxItem)?.Content?.ToString() ?? _settings.SpeechLanguage;
        _settings.SaveAudio = SaveAudioCheck.IsChecked == true;
        _settings.AudioSavePath = AudioSavePathBox.Text.Trim();
        _settings.MicrophoneDevice = MicrophoneBox.Text.Trim();

        _settings.SmtpHost = SmtpHostBox.Text.Trim();
        _settings.SmtpPort = port;
        _settings.SmtpUser = SmtpUserBox.Text.Trim();
        _settings.SmtpFrom = SmtpFromBox.Text.Trim();
        _settings.SmtpPassword = SmtpPasswordBox.Password;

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
        SaveStatus.Text = "Impostazioni salvate.";
        SaveStatus.SetResourceReference(TextBlock.ForegroundProperty, "color-success");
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
