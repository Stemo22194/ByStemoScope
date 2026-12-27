using System.IO;
using System.Windows;
using System.Windows.Controls;
using ByStemo.Scope.Core.Models;
using Microsoft.Win32;

namespace ByStemo.Scope.UI.Models;

/// <summary>Draws the first page of a document. The number is its place in the list of documents.</summary>
public delegate byte[] ModelRenderer(DocumentModel model, int document);

/// <summary>Chooses the document model, and makes, imports, exports and deletes those of the user.</summary>
public partial class ModelPicker : UserControl
{
    private const string AppName = "ByStemo Scope";
    private ModelLibrary _library = null!;
    private string? _company;
    private bool _filling;

    /// <summary>Called in the window's thread, so it can read the fields; what it returns runs in the background.</summary>
    public Func<ModelRenderer> Renderer { get; set; } = null!;
    public string[] Documents { get; set; } = Array.Empty<string>();
    public event Action? Changed;

    public DocumentModel Selected => (ModelBox.SelectedItem as ComboBoxItem)?.Tag as DocumentModel ?? DocumentModel.Standard();

    public ModelPicker() => InitializeComponent();

    public void Show(ModelLibrary library, string? company, string? selected)
    {
        (_library, _company) = (library, company);
        Fill(selected);
    }

    private void Fill(string? selected)
    {
        _filling = true;
        ModelBox.Items.Clear();
        foreach (var model in _library.List(_company, selected))
            ModelBox.Items.Add(new ComboBoxItem { Content = model.Id == DocumentModel.StandardId ? "Standard, senza marchi" : model.Name, Tag = model, IsSelected = model.Id == selected });
        if (ModelBox.SelectedItem == null) ModelBox.SelectedIndex = 0;
        _filling = false;
        ModelBox_Changed(this, null);
    }

    private void ModelBox_Changed(object sender, SelectionChangedEventArgs? e)
    {
        if (_filling) return;
        DeleteButton.IsEnabled = !Selected.BuiltIn;
        EditButton.Content = Selected.BuiltIn ? "Personalizza" : "Modifica";
        EditButton.ToolTip = Selected.BuiltIn ? "Crea un modello tuo partendo da questo" : null;
        Changed?.Invoke();
    }

    private void Edit_Click(object sender, RoutedEventArgs e)
    {
        var model = Selected.Copy();
        if (model.BuiltIn) (model.Id, model.Name) = ("", model.Id == DocumentModel.StandardId ? "Il mio modello" : model.Name + " personalizzato");
        Open(model);
    }

    private void Open(DocumentModel model)
    {
        var window = new ModelWindow(model, _library, Renderer(), Documents) { Owner = Window.GetWindow(this) };
        if (window.ShowDialog() == true) Fill(model.Id);
    }

    private async void Import_Click(object sender, RoutedEventArgs e)
    {
        const string models = "*" + DocumentModel.Extension;
        var dialog = new OpenFileDialog { Title = "Importa un modello o la tua carta intestata", Filter = $"Modelli e carta intestata|{models};*.pdf;*.png;*.jpg;*.jpeg;*.svg|Modelli|{models}|{LetterheadFile.Filter}" };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        IsEnabled = false;
        try
        {
            if (dialog.FileName.EndsWith(DocumentModel.Extension, StringComparison.OrdinalIgnoreCase))
            {
                var model = _library.Import(dialog.FileName);
                var render = Renderer();
                // A file with a broken picture is refused now, not when a document is needed.
                try { await Task.Run(() => render(model, 0)); }
                catch (Exception ex) { throw new ModelException("Il modello contiene un'immagine non leggibile.", ex); }
                _library.Save(model);
                Fill(model.Id);
                return;
            }
            var letterhead = DocumentModel.Standard();
            (letterhead.Id, letterhead.Name, letterhead.Cover) = ("", "Carta intestata", CoverStyle.CartaIntestata);
            letterhead.Letterhead = await LetterheadFile.ReadAsync(dialog.FileName);
            Open(letterhead);
        }
        catch (ModelException ex) { Warn(ex.Message); }
        finally { IsEnabled = true; }
    }

    private void Export_Click(object sender, RoutedEventArgs e)
    {
        var name = string.Concat(Selected.Name.Select(ch => Path.GetInvalidFileNameChars().Contains(ch) ? '-' : ch));
        var dialog = new SaveFileDialog { Title = "Esporta il modello", Filter = "Modello di documento|*" + DocumentModel.Extension, DefaultExt = DocumentModel.Extension, FileName = name };
        if (dialog.ShowDialog(Window.GetWindow(this)) != true) return;
        try { _library.Export(Selected, dialog.FileName); }
        catch (ModelException ex) { Warn(ex.Message); }
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (MessageBox.Show(Window.GetWindow(this)!, $"Eliminare il modello \"{Selected.Name}\"?\n\nI modelli sono in comune tra Scope e Check: sparisce da entrambi. I documenti già creati restano.", AppName,
                MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        try { _library.Delete(Selected); Fill(null); }
        catch (ModelException ex) { Warn(ex.Message); }
    }

    private void Warn(string message) => MessageBox.Show(Window.GetWindow(this)!, message, AppName, MessageBoxButton.OK, MessageBoxImage.Warning);
}
