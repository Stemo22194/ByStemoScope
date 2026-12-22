using System.Collections.Generic;
using System.Windows;

namespace ByStemo.Scope.UI.Windows;

public partial class ClientViewWindow : Window
{
    public ClientViewWindow(string title, List<string> features, string total)
    {
        InitializeComponent();
        ProjectTitleText.Text = title;
        FeaturesList.ItemsSource = features;
        TotalText.Text = total;
    }

    private void Close_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
