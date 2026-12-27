using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;
using ByStemo.Scope.Core;
using Serilog;

namespace ByStemo.Scope.UI.Views;

/// <summary>Appears at the start only when a newer version can be installed. Offline it stays hidden.</summary>
public partial class UpdateBar : UserControl
{
    private AppUpdate? _update;
    private bool _asked;

    public UpdateBar() => InitializeComponent();

    private async void Bar_Loaded(object sender, RoutedEventArgs e)
    {
        if (_asked) return;
        _asked = true;
        var current = typeof(App).Assembly.GetName().Version!;
        try
        {
            _update = await Updates.FindAsync(current);
            if (_update == null) return;
            Message.Text = $"È disponibile Scope {_update.Version}. Stai usando la {current.ToString(3)}: installa la versione più recente.";
            Visibility = Visibility.Visible;
        }
        // Whatever goes wrong here must not disturb the work.
        catch (Exception ex) { Log.Warning(ex, "Ricerca di una nuova versione non riuscita"); }
    }

    private void Download_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            Process.Start(new ProcessStartInfo(_update!.Installer.AbsoluteUri) { UseShellExecute = true })?.Dispose();
            Message.Text = "Il download si apre nel browser. Quando è finito, chiudi Scope e avvia il file scaricato: i tuoi dati restano al loro posto.";
            DownloadButton.Content = "Scarica di nuovo";
            LaterButton.Content = "Chiudi";
            LaterButton.ToolTip = null;
        }
        catch (Exception ex)
        {
            Log.Warning(ex, "Download della nuova versione non aperto");
            Message.Text = $"Il browser non si è aperto. Scarica la versione da github.com/{Updates.Repository}/releases";
        }
    }

    private void Later_Click(object sender, RoutedEventArgs e) => Visibility = Visibility.Collapsed;
}
