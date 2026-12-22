using System;
using System.Windows.Controls;

namespace ByStemo.Scope.UI;

public class NavigationService
{
    public event Action<Page, string, string?>? Navigated;

    public void Navigate(Page page, string title, string? subtitle = null)
    {
        Navigated?.Invoke(page, title, subtitle);
    }
}

public static class AppServices
{
    public static NavigationService Navigation { get; } = new();
}
