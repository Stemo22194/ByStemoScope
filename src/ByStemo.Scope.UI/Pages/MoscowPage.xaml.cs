using System.Windows;
using System.Windows.Controls;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.UI.Pages;

public partial class MoscowPage : Page
{
    private readonly List<FeatureItem> _items;

    public MoscowPage(List<FeatureItem> items)
    {
        InitializeComponent();
        _items = items;
        Loaded += (s, e) => Render();
    }

    private void Render()
    {
        MustList.ItemsSource = _items.Where(i => i.Priority == FeaturePriority.Must).ToList();
        ShouldList.ItemsSource = _items.Where(i => i.Priority == FeaturePriority.Should).ToList();
        CouldList.ItemsSource = _items.Where(i => i.Priority == FeaturePriority.Could).ToList();
        WontList.ItemsSource = _items.Where(i => i.Priority == FeaturePriority.Wont).ToList();
    }

    // Helper
    public class FeatureItem
    {
        public string Name { get; set; } = "";
        public FeaturePriority Priority { get; set; } = FeaturePriority.Should;
    }
}