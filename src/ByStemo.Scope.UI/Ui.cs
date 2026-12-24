using System;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Interop;
using System.Windows.Media;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.UI;

/// <summary>Attached properties shared by the control templates.</summary>
public static class Ui
{
    public static readonly DependencyProperty IconProperty = DependencyProperty.RegisterAttached(
        "Icon", typeof(Geometry), typeof(Ui), new PropertyMetadata(null));
    public static Geometry? GetIcon(DependencyObject d) => (Geometry?)d.GetValue(IconProperty);
    public static void SetIcon(DependencyObject d, Geometry? value) => d.SetValue(IconProperty, value);

    public static readonly DependencyProperty PlaceholderProperty = DependencyProperty.RegisterAttached(
        "Placeholder", typeof(string), typeof(Ui), new PropertyMetadata(null));
    public static string? GetPlaceholder(DependencyObject d) => (string?)d.GetValue(PlaceholderProperty);
    public static void SetPlaceholder(DependencyObject d, string? value) => d.SetValue(PlaceholderProperty, value);

    public static readonly DependencyProperty CornerProperty = DependencyProperty.RegisterAttached(
        "Corner", typeof(CornerRadius), typeof(Ui), new PropertyMetadata(new CornerRadius(20)));
    public static CornerRadius GetCorner(DependencyObject d) => (CornerRadius)d.GetValue(CornerProperty);
    public static void SetCorner(DependencyObject d, CornerRadius value) => d.SetValue(CornerProperty, value);

    // Resource keys instead of brushes, so data-bound colours follow theme changes.
    public static readonly DependencyProperty BackgroundKeyProperty = DependencyProperty.RegisterAttached(
        "BackgroundKey", typeof(string), typeof(Ui), new PropertyMetadata(null, (d, e) =>
        {
            if (e.NewValue is string key && d is FrameworkElement element)
                element.SetResourceReference(d is Border ? Border.BackgroundProperty : Control.BackgroundProperty, key);
        }));
    public static string? GetBackgroundKey(DependencyObject d) => (string?)d.GetValue(BackgroundKeyProperty);
    public static void SetBackgroundKey(DependencyObject d, string? value) => d.SetValue(BackgroundKeyProperty, value);

    public static readonly DependencyProperty ForegroundKeyProperty = DependencyProperty.RegisterAttached(
        "ForegroundKey", typeof(string), typeof(Ui), new PropertyMetadata(null, (d, e) =>
        {
            if (e.NewValue is string key && d is FrameworkElement element)
                element.SetResourceReference(TextElement.ForegroundProperty, key);
        }));
    public static string? GetForegroundKey(DependencyObject d) => (string?)d.GetValue(ForegroundKeyProperty);
    public static void SetForegroundKey(DependencyObject d, string? value) => d.SetValue(ForegroundKeyProperty, value);

    // Border.CornerRadius does not clip children; this does.
    public static readonly DependencyProperty RoundClipProperty = DependencyProperty.RegisterAttached(
        "RoundClip", typeof(double), typeof(Ui), new PropertyMetadata(0d, (d, e) =>
        {
            if (d is not FrameworkElement element) return;
            var radius = (double)e.NewValue;
            element.SizeChanged += (_, args) =>
                element.Clip = new RectangleGeometry(new Rect(args.NewSize), radius, radius);
        }));
    public static double GetRoundClip(DependencyObject d) => (double)d.GetValue(RoundClipProperty);
    public static void SetRoundClip(DependencyObject d, double value) => d.SetValue(RoundClipProperty, value);

    // Blends the native title bar with the app background (Windows 11; ignored elsewhere).
    public static readonly DependencyProperty TintCaptionProperty = DependencyProperty.RegisterAttached(
        "TintCaption", typeof(bool), typeof(Ui), new PropertyMetadata(false, (d, e) =>
        {
            if (d is not Window window || e.NewValue is not true) return;
            void Apply() => TintCaption(window);
            window.SourceInitialized += (_, _) => Apply();
            ThemeManager.ThemeChanged += Apply;
            window.Closed += (_, _) => ThemeManager.ThemeChanged -= Apply;
        }));
    public static bool GetTintCaption(DependencyObject d) => (bool)d.GetValue(TintCaptionProperty);
    public static void SetTintCaption(DependencyObject d, bool value) => d.SetValue(TintCaptionProperty, value);

    private const int DwmwaCaptionColor = 35;

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    private static void TintCaption(Window window)
    {
        if (window.TryFindResource("color-background") is not SolidColorBrush brush) return;
        var handle = new WindowInteropHelper(window).Handle;
        if (handle == IntPtr.Zero) return;
        var c = brush.Color;
        var colorRef = c.R | (c.G << 8) | (c.B << 16);
        _ = DwmSetWindowAttribute(handle, DwmwaCaptionColor, ref colorRef, sizeof(int));
    }
}

/// <summary>Line icon drawn on a 24x24 grid; takes its colour from the inherited foreground.</summary>
public class Icon : FrameworkElement
{
    public static readonly DependencyProperty DataProperty = DependencyProperty.Register(
        nameof(Data), typeof(Geometry), typeof(Icon),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
        typeof(Icon), new FrameworkPropertyMetadata(Brushes.Black,
            FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

    public Geometry? Data
    {
        get => (Geometry?)GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public Brush Foreground
    {
        get => (Brush)GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override void OnRender(DrawingContext dc)
    {
        if (Data == null || ActualWidth <= 0) return;
        var scale = Math.Min(ActualWidth, ActualHeight) / 24d;
        var pen = new Pen(Foreground, 1.4 / scale)
        {
            StartLineCap = PenLineCap.Round,
            EndLineCap = PenLineCap.Round,
            LineJoin = PenLineJoin.Round
        };
        dc.PushTransform(new ScaleTransform(scale, scale));
        dc.DrawGeometry(null, pen, Data);
        dc.Pop();
    }
}

/// <summary>Italian labels and colour keys for the domain enums.</summary>
public class LabelConverter : IValueConverter
{
    public static string For(ProjectType type) => Labels.For(type);

    public static string For(ProjectStatus status) => Labels.For(status);

    /// <summary>Statuses in the order a project normally goes through them.</summary>
    public static readonly ProjectStatus[] StatusFlow =
    {
        ProjectStatus.Draft, ProjectStatus.Proposed, ProjectStatus.Accepted,
        ProjectStatus.InProgress, ProjectStatus.Completed, ProjectStatus.Rejected
    };

    public static string SoftKey(ProjectStatus status) => status switch
    {
        ProjectStatus.Proposed => "color-warning-soft",
        ProjectStatus.Accepted => "color-info-soft",
        ProjectStatus.InProgress => "color-accent-soft",
        ProjectStatus.Completed => "color-success-soft",
        ProjectStatus.Rejected => "color-danger-soft",
        _ => "color-surface-muted"
    };

    public static string DotKey(ProjectStatus status) => status switch
    {
        ProjectStatus.Proposed => "color-warning",
        ProjectStatus.Accepted => "color-primary",
        ProjectStatus.InProgress => "color-accent",
        ProjectStatus.Completed => "color-success",
        ProjectStatus.Rejected => "color-danger",
        _ => "color-secondary"
    };

    public static string PriorityKey(string? priority) => priority switch
    {
        "Must" => "color-danger",
        "Should" => "color-warning",
        "Could" => "color-info",
        _ => "color-secondary"
    };

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) => value switch
    {
        ProjectType type => For(type),
        ProjectStatus status when parameter as string == "status-dot" => DotKey(status),
        ProjectStatus status => For(status),
        string priority when parameter as string == "priority-key" => PriorityKey(priority),
        "Wont" => "Won't",
        _ => value
    };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
