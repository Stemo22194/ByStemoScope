using System;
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
        ThemeManager.Initialize();
        InitializeComponent();
        AppServices.Navigation.Navigated += OnNavigated;
        Navigate(new DashboardPage(), "Dashboard", "Panoramica delle tue consulenze");
    }

    private void OnNavigated(Page page, string title, string? subtitle)
    {
        HeaderTitle.Text = title;
        HeaderSubtitle.Text = subtitle ?? string.Empty;
        ContentHost.Content = page;

        if (page is FrameworkElement element)
        {
            element.Opacity = 0;
            var transform = new TranslateTransform(0, 8);
            element.RenderTransform = transform;

            var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };
            element.BeginAnimation(OpacityProperty,
                new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220)) { EasingFunction = ease });
            transform.BeginAnimation(TranslateTransform.YProperty,
                new DoubleAnimation(8, 0, TimeSpan.FromMilliseconds(260)) { EasingFunction = ease });
        }

        Button? nav = title switch
        {
            "Dashboard" => NavDashboard,
            "Nuova consulenza" => NavNewConsultation,
            "Clienti" => NavClients,
            "Impostazioni" => NavSettings,
            _ => null
        };
        SetActiveNav(nav);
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
                    Navigate(new SettingsPage(), "Impostazioni", "Profilo, tariffe e preferenze");
                    e.Handled = true;
                    return;
            }
        }

        base.OnPreviewKeyDown(e);
    }
}




