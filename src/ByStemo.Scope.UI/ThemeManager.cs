using System;
using System.IO;
using System.Windows;

namespace ByStemo.Scope.UI;

public static class ThemeManager
{
    private static readonly string[] Themes = { "core", "dynamic", "signature" };
    private static ResourceDictionary? _themeDictionary;

    public static string CurrentTheme { get; private set; } = "core";

    public static string[] ThemesList => Themes;

    public static void Initialize()
    {
        var theme = ReadTheme();
        if (Array.IndexOf(Themes, theme) < 0)
            theme = "core";

        Apply(theme, persist: false);
    }

    public static bool Apply(string theme, bool persist = true)
    {
        if (Array.IndexOf(Themes, theme) < 0)
            return false;

        var app = Application.Current;
        if (app == null)
            return false;

        if (_themeDictionary != null)
            app.Resources.MergedDictionaries.Remove(_themeDictionary);

        var assemblyName = typeof(App).Assembly.GetName().Name;
        _themeDictionary = new ResourceDictionary
        {
            Source = new Uri($"pack://application:,,,/{assemblyName};component/Resources/Themes/{theme}.xaml")
        };
        app.Resources.MergedDictionaries.Add(_themeDictionary);

        CurrentTheme = theme;
        if (persist)
            SaveTheme(theme);

        return true;
    }

    private static string ReadTheme()
    {
        try
        {
            var path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ByStemo", "Scope", "theme.txt");
            return File.Exists(path) ? File.ReadAllText(path).Trim() : "core";
        }
        catch
        {
            return "core";
        }
    }

    private static void SaveTheme(string theme)
    {
        try
        {
            var dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "ByStemo", "Scope");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "theme.txt"), theme);
        }
        catch
        {
            // Theme persistence is best-effort.
        }
    }
}
