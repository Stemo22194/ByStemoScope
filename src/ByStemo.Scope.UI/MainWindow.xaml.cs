using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using ByStemo.Scope.UI.Pages;

namespace ByStemo.Scope.UI;

public partial class MainWindow : Window
{
    private Button? _activeNav;

    public MainWindow()
    {
        InitializeComponent();
        AppServices.Navigation.Navigated += OnNavigated;
        ThemeManager.ThemeChanged += UpdateSwatches;
        UpdateSwatches();
        Navigate(new DashboardPage(), "Dashboard", "Panoramica delle tue consulenze");
    }

    private void OnNavigated(Page page, string title, string? subtitle)
    {
        HeaderTitle.Text = title;
        HeaderSubtitle.Text = page is DashboardPage ? TodayText() : subtitle ?? string.Empty;
        ContentHost.Content = page;

        // Follows the Windows "animation effects" accessibility setting.
        if (SystemParameters.ClientAreaAnimation)
        {
            var transform = new TranslateTransform(0, 14);
            page.RenderTransform = transform;

            var ease = new QuinticEase { EasingMode = EasingMode.EaseOut };
            page.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(320)) { EasingFunction = ease });
            transform.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(14, 0, TimeSpan.FromMilliseconds(520)) { EasingFunction = ease });
        }

        Button? nav = title switch
        {
            "Dashboard" => NavDashboard,
            "Nuova consulenza" => NavNewConsultation,
            "Clienti" => NavClients,
            "Catalogo" => NavCatalog,
            "Impostazioni" => NavSettings,
            _ => null
        };
        SetActiveNav(nav);
        NewConsultationButton.Visibility = nav == NavNewConsultation ? Visibility.Collapsed : Visibility.Visible;
    }

    private static string TodayText()
    {
        var text = DateTime.Now.ToString("dddd d MMMM yyyy", CultureInfo.GetCultureInfo("it-IT"));
        return char.ToUpper(text[0]) + text[1..];
    }

    private void UpdateSwatches()
    {
        foreach (var swatch in new[] { SwatchCore, SwatchDynamic, SwatchSignature })
        {
            var selected = (string)swatch.Tag == ThemeManager.CurrentTheme;
            swatch.BorderBrush = selected ? Brushes.White : Brushes.Transparent;
            if (selected)
                ThemeLabel.Text = $"Tema {char.ToUpper(ThemeManager.CurrentTheme[0])}{ThemeManager.CurrentTheme[1..]}";
        }
    }

    private void SetActiveNav(Button? nav)
    {
        if (_activeNav == nav)
            return;

        if (_activeNav != null)
            _activeNav.Style = (Style)FindResource("NavItem");

        _activeNav = nav;

        if (_activeNav != null)
            _activeNav.Style = (Style)FindResource("NavItemActive");
    }

    private void Nav_Click(object sender, RoutedEventArgs e)
    {
        switch ((sender as Button)?.Tag as string)
        {
            case "dashboard":
                Navigate(new DashboardPage(), "Dashboard", "Panoramica delle tue consulenze");
                break;
            case "new":
                Navigate(new ClientSelectionPage(), "Nuova consulenza", "Seleziona un cliente per iniziare una nuova consulenza");
                break;
            case "clients":
                Navigate(new ClientsPage(), "Clienti", "Rubrica e schede dei clienti");
                break;
            case "catalog":
                Navigate(new CatalogPage(), "Catalogo", "Funzionalità proposte nelle consulenze");
                break;
            case "settings":
                Navigate(new SettingsPage(), "Impostazioni", "Profilo, tariffe e preferenze");
                break;
        }
    }

    private void NewConsultation_Click(object sender, RoutedEventArgs e)
    {
        Navigate(new ClientSelectionPage(), "Nuova consulenza", "Seleziona un cliente per iniziare una nuova consulenza");
    }

    private void Theme_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.Tag is string theme)
            ThemeManager.Apply(theme);
    }

    private void Navigate(Page page, string title, string? subtitle = null)
        => AppServices.Navigation.Navigate(page, title, subtitle);

    private TextBox? SearchField()
        => ContentHost.Content is Page page ? (page.FindName("SearchBox") ?? page.FindName("FeatureSearch")) as TextBox : null;

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.N && Keyboard.Modifiers == ModifierKeys.Control)
        {
            NewConsultation_Click(this, new RoutedEventArgs());
            e.Handled = true;
            return;
        }

        if (Keyboard.Modifiers == ModifierKeys.Control)
        {
            switch (e.Key)
            {
                case Key.D1:
                    Navigate(new DashboardPage(), "Dashboard", "Panoramica delle tue consulenze");
                    e.Handled = true;
                    return;
                case Key.D2:
                    Navigate(new ClientSelectionPage(), "Nuova consulenza", "Seleziona un cliente per iniziare una nuova consulenza");
                    e.Handled = true;
                    return;
                case Key.D3:
                    Navigate(new ClientsPage(), "Clienti", "Rubrica e schede dei clienti");
                    e.Handled = true;
                    return;
                case Key.D4:
                    Navigate(new CatalogPage(), "Catalogo", "Funzionalità proposte nelle consulenze");
                    e.Handled = true;
                    return;
                case Key.K when ContentHost.Content is ConsultationPage consultation:
                    consultation.FocusQuickLine();
                    e.Handled = true;
                    return;
                case Key.F when SearchField() is { } search:
                    if (ContentHost.Content is ConsultationPage { FeaturesTab: { } features } page)
                    {
                        // The search field is in the first section.
                        features.IsChecked = true;
                        page.UpdateLayout();
                    }
                    search.Focus();
                    search.SelectAll();
                    e.Handled = true;
                    return;
                case Key.D5:
                    Navigate(new SettingsPage(), "Impostazioni", "Profilo, tariffe e preferenze");
                    e.Handled = true;
                    return;
            }
        }

        base.OnPreviewKeyDown(e);
    }
}
