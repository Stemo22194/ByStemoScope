using System;
using System.Linq;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using System.Windows.Controls;
using System.Windows.Media;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.UI.Pages;

public partial class SettingsPage : Page
{
    private readonly AppSettings _settings;

    public SettingsPage()
    {
        InitializeComponent();
        _settings = App.Services.GetRequiredService<AppSettings>();
        Loaded += (_, _) => LoadSettings();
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

        SaveStatus.Text = "Modifiche non salvate";
        SaveStatus.Foreground = FindBrush("color-text-muted");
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
            !int.TryParse(SmtpPortBox.Text, out var port) || port < 1 || port > 65535)
        {
            SaveStatus.Text = "Controlla i valori numerici inseriti.";
            SaveStatus.Foreground = FindBrush("color-danger");
            return;
        }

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

        SaveStatus.Text = "Impostazioni salvate.";
        SaveStatus.Foreground = FindBrush("color-success");
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        LoadSettings();
        SaveStatus.Text = "Modifiche annullate.";
        SaveStatus.Foreground = FindBrush("color-text-muted");
    }

    private void ThemeChoice_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string theme && ThemeManager.Apply(theme))
        {
            ThemeInfo.Text = $"Tema attivo: {ThemeName(theme)}";
            UpdateThemeButtons();
        }
    }

    private void UpdateThemeButtons()
    {
        var theme = ThemeManager.CurrentTheme;

        SetThemeButton(ThemeCore, theme == "core");
        SetThemeButton(ThemeDynamic, theme == "dynamic");
        SetThemeButton(ThemeSignature, theme == "signature");
    }

    private static void SetThemeButton(Button button, bool selected)
    {
        button.Background = FindBrush(selected ? "color-accent-soft" : "color-surface");
        button.BorderBrush = FindBrush(selected ? "color-accent" : "color-border");
    }

    private static string ThemeName(string theme) => theme switch
    {
        "dynamic" => "Dynamic",
        "signature" => "Signature",
        _ => "Core"
    };

    private static Brush FindBrush(string key)
    {
        if (Application.Current?.TryFindResource(key) is Brush brush)
            return brush;
        return System.Windows.Media.Brushes.Gray;
    }
}



