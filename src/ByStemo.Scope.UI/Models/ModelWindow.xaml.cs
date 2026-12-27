using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ByStemo.Scope.Core.Models;
using Microsoft.Win32;

namespace ByStemo.Scope.UI.Models;

/// <summary>Edits a model, with the first page of a sample document next to it.</summary>
public partial class ModelWindow : Window
{
    private static readonly (string Name, string Ink, string Paper, string Accent)[] Combinations =
    {
        ("Grafite e blu", "#1F2430", "#FFFFFF", "#3E6286"), ("Verde bosco", "#1E2B25", "#FFFFFF", "#3C7A57"), ("Bordeaux", "#2B1E22", "#FFFFFF", "#8C2F45"),
        ("Bianco e nero", "#1A1A1A", "#FFFFFF", "#1A1A1A"), ("Sabbia", "#2C2721", "#FAF7F1", "#9A6B35")
    };

    private readonly DocumentModel _model;
    private readonly ModelLibrary _library;
    private readonly ModelRenderer _render;
    private readonly DispatcherTimer _pause = new() { Interval = TimeSpan.FromMilliseconds(350) };
    private bool _filling = true;
    private int _turn;

    /// <summary>The model is changed only when it is saved.</summary>
    public ModelWindow(DocumentModel model, ModelLibrary library, ModelRenderer render, string[] documents)
    {
        InitializeComponent();
        (_model, _library, _render) = (model, library, render);

        void Cover(CoverStyle style, string text) => CoverBox.Items.Add(new ComboBoxItem { Content = text, Tag = style, IsSelected = model.Cover == style });
        Cover(CoverStyle.Semplice, "Semplice, su fondo chiaro");
        Cover(CoverStyle.Fascia, "Fascia colorata");
        Cover(CoverStyle.CartaIntestata, "La mia carta intestata");
        if (model.Cover == CoverStyle.Bande) Cover(CoverStyle.Bande, "Bande diagonali");

        ColorsBox.Items.Add(new ComboBoxItem { Content = model.FollowsPalette ? "Palette del programma" : "Personalizzati", Tag = ("", model.Ink ?? "", model.Paper ?? "", model.Accent ?? ""), IsSelected = true });
        foreach (var combination in Combinations)
            ColorsBox.Items.Add(new ComboBoxItem { Content = combination.Name, Tag = combination, IsSelected = (combination.Ink, combination.Paper, combination.Accent) == (model.Ink, model.Paper, model.Accent) });

        var fonts = new[] { "Manrope", "Inter" }.Concat(Fonts.SystemFontFamilies.Select(family => family.Source).Order(StringComparer.CurrentCultureIgnoreCase)).Distinct().ToList();
        foreach (var (box, chosen) in new[] { (TitleFontBox, model.TitleFont), (TextFontBox, model.TextFont) })
        {
            // The font of a model made elsewhere may be missing here.
            box.ItemsSource = fonts.Contains(chosen) ? fonts : fonts.Prepend(chosen).ToList();
            box.SelectedItem = chosen;
        }

        foreach (var document in documents) DocumentBox.Items.Add(new ComboBoxItem { Content = document });
        DocumentBox.SelectedIndex = 0;
        DocumentBox.Visibility = documents.Length > 1 ? Visibility.Visible : Visibility.Collapsed;

        (NameBox.Text, MottoBox.Text, FooterBox.Text) = (model.Name, model.Motto, model.Footer);
        (TopBox.Text, BottomBox.Text) = (model.TopMargin.ToString(), model.BottomMargin.ToString());
        (InkBox.Text, PaperBox.Text, AccentBox.Text) = (model.Ink ?? "", model.Paper ?? "", model.Accent ?? "");
        WithNameCheck.IsChecked = model.LogoWithName;
        // Not in the same window of Check
        (BriefBox.Text, QuoteBox.Text, RecapBox.Text) = (model.BriefTitle, model.QuoteTitle, model.RecapTitle);
        StepsBox.Text = string.Join(Environment.NewLine, model.NextSteps);
        SignatureCheck.IsChecked = model.Signature;
        ShowPictures();

        ColorsBox.SelectionChanged += (_, _) =>
        {
            if ((ColorsBox.SelectedItem as ComboBoxItem)?.Tag is ValueTuple<string, string, string, string> c) (InkBox.Text, PaperBox.Text, AccentBox.Text) = (c.Item2, c.Item3, c.Item4);
        };
        AddHandler(System.Windows.Controls.Primitives.TextBoxBase.TextChangedEvent, new TextChangedEventHandler((_, _) => Later()));
        AddHandler(System.Windows.Controls.Primitives.Selector.SelectionChangedEvent, new SelectionChangedEventHandler((_, _) => Later()));
        AddHandler(System.Windows.Controls.Primitives.ButtonBase.ClickEvent, new RoutedEventHandler((_, e) => { if (e.OriginalSource is CheckBox) Later(); }));
        _pause.Tick += (_, _) => { _pause.Stop(); Draw(); };
        Closed += (_, _) => { _pause.Stop(); _turn++; };
        _filling = false;
        Draw();
    }

    private void Later()
    {
        if (_filling) return;
        ShowPictures();
        _pause.Stop();
        _pause.Start();
    }

    private void ShowPictures()
    {
        var letterhead = (CoverStyle)((ComboBoxItem)CoverBox.SelectedItem).Tag == CoverStyle.CartaIntestata;
        LetterheadPanel.Visibility = letterhead ? Visibility.Visible : Visibility.Collapsed;
        BrandPanel.Visibility = letterhead ? Visibility.Collapsed : Visibility.Visible;
        LetterheadBox.Text = _model.Letterhead == null ? "" : "Scelta";
        LogoBox.Text = _model.Logo == null ? "" : "Logo di questo modello";
        NoLogoButton.IsEnabled = _model.Logo != null;
        foreach (var (box, sample) in new[] { (InkBox, InkSample), (PaperBox, PaperSample), (AccentBox, AccentSample) })
            try { sample.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(box.Text.Trim())); }
            catch (Exception ex) when (ex is FormatException or NotSupportedException or NullReferenceException) { sample.Background = Brushes.Transparent; }
    }

    /// <summary>What is written in the fields, or null with the reason below.</summary>
    private DocumentModel? Read()
    {
        static string? Color(TextBox box) => box.Text.Trim() is { Length: > 0 } text ? text : null;
        var model = _model.Copy();
        (model.Name, model.Motto, model.Footer) = (NameBox.Text, MottoBox.Text, FooterBox.Text);
        model.Cover = (CoverStyle)((ComboBoxItem)CoverBox.SelectedItem).Tag;
        (model.Ink, model.Paper, model.Accent) = (Color(InkBox), Color(PaperBox), Color(AccentBox));
        (model.TitleFont, model.TextFont) = ((string)TitleFontBox.SelectedItem, (string)TextFontBox.SelectedItem);
        model.LogoWithName = WithNameCheck.IsChecked == true;
        // Not in the same window of Check
        (model.BriefTitle, model.QuoteTitle, model.RecapTitle) = (BriefBox.Text, QuoteBox.Text, RecapBox.Text);
        model.NextSteps = StepsBox.Text.Split('\n').ToList();
        model.Signature = SignatureCheck.IsChecked == true;
        string? problem = null;
        if (int.TryParse(TopBox.Text, out var top) && int.TryParse(BottomBox.Text, out var bottom) && top is >= 10 and <= 110 && bottom is >= 10 and <= 80) (model.TopMargin, model.BottomMargin) = (top, bottom);
        else if (model.Cover == CoverStyle.CartaIntestata) problem = "Lo spazio in alto va da 10 a 110 mm, quello in basso da 10 a 80.";
        problem ??= model.Problem();
        ProblemText.Text = problem ?? "";
        return problem == null ? model : null;
    }

    private async void Draw()
    {
        if (Read() is not { } model) return;
        var (turn, document) = (++_turn, Math.Max(0, DocumentBox.SelectedIndex));
        try
        {
            var page = await Task.Run(() => _render(model, document));
            if (turn != _turn) return;
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = new MemoryStream(page);
            image.EndInit();
            Sheet.Source = image;
        }
        catch (Exception) when (turn != _turn) { }
        catch (Exception) { ProblemText.Text = "L'anteprima non è riuscita: controlla che il logo e la carta intestata siano immagini leggibili."; }
    }

    private void NoLogo_Click(object sender, RoutedEventArgs e) { _model.Logo = null; Later(); }

    private async void Logo_Click(object sender, RoutedEventArgs e)
    {
        if (await Pick("Scegli il logo", "Immagini|*.png;*.jpg;*.jpeg;*.svg") is { } picture) { _model.Logo = picture; Later(); }
    }

    private async void Letterhead_Click(object sender, RoutedEventArgs e)
    {
        if (await Pick("Scegli la carta intestata", LetterheadFile.Filter) is { } picture) { _model.Letterhead = picture; Later(); }
    }

    private async Task<byte[]?> Pick(string title, string filter)
    {
        var dialog = new OpenFileDialog { Title = title, Filter = filter };
        if (dialog.ShowDialog(this) != true) return null;
        try { return await LetterheadFile.ReadAsync(dialog.FileName); }
        catch (ModelException ex) { ProblemText.Text = ex.Message; return null; }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (Read() is not { } model) return;
        IsEnabled = false;
        try
        {
            // A model that cannot be drawn would fail in front of a client.
            try { await Task.Run(() => _render(model, 0)); }
            catch (Exception ex) { throw new ModelException("Il logo o la carta intestata non sono immagini leggibili.", ex); }
            _library.Save(model);
            _model.Id = model.Id;
            DialogResult = true;
        }
        catch (ModelException ex) { ProblemText.Text = ex.Message; IsEnabled = true; }
    }
}
