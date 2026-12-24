using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using ByStemo.Scope.Core.Models;

namespace ByStemo.Scope.UI.Windows;

/// <summary>Creates or edits a custom feature. The caller stores <see cref="Result"/>.</summary>
public partial class FeatureDialog : Window
{
    private const string AllTypes = "Tutti i tipi di progetto";
    private static readonly ProjectType[] Types = Enum.GetValues<ProjectType>();

    private readonly Feature? _original;
    private readonly int? _projectId;

    /// <param name="projectId">Open project, or null when working on the catalogue only.</param>
    public FeatureDialog(int? projectId, Feature? original = null)
    {
        InitializeComponent();
        _projectId = projectId;
        _original = original;

        CategoryCombo.ItemsSource = Enum.GetValues<FeatureCategory>();
        CategoryCombo.SelectedItem = original?.Category ?? FeatureCategory.Altro;
        TypeCombo.ItemsSource = Types.Select(LabelConverter.For).Prepend(AllTypes).ToList();
        TypeCombo.SelectedIndex = original?.ProjectType is { } type ? Array.IndexOf(Types, type) + 1 : 0;

        if (projectId == null)
        {
            GlobalScope.IsChecked = true;
            ScopePanel.Visibility = Visibility.Collapsed;
        }

        if (original == null)
            return;

        Title = HeadingText.Text = "Modifica funzionalità";
        NameBox.Text = original.Name;
        DescriptionBox.Text = original.Description ?? string.Empty;
        DaysBox.Text = original.EstimatedDays.ToString(CultureInfo.CurrentCulture);
        GlobalScope.IsChecked = original.ProjectId == null;

        // Other projects may already use a global feature, so it cannot become private again.
        ProjectScope.IsEnabled = original.ProjectId != null;
    }

    public Feature? Result { get; private set; }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        var name = NameBox.Text.Trim();
        if (name.Length == 0)
        {
            ErrorText.Text = "Il nome è obbligatorio.";
            NameBox.Focus();
            return;
        }

        // Accept both 1,5 and 1.5 whatever the Windows language.
        if (!double.TryParse(DaysBox.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var days)
            || days <= 0 || days > 365)
        {
            ErrorText.Text = "Indica i giorni con un numero tra 0,1 e 365.";
            DaysBox.Focus();
            return;
        }

        var global = GlobalScope.IsChecked == true;
        Result = new Feature
        {
            Id = _original?.Id ?? 0,
            Name = name,
            Description = DescriptionBox.Text.Trim() is { Length: > 0 } text ? text : null,
            Category = (FeatureCategory)CategoryCombo.SelectedItem,
            EstimatedDays = days,
            ProjectType = global && TypeCombo.SelectedIndex > 0 ? Types[TypeCombo.SelectedIndex - 1] : null,
            ProjectId = global ? null : _projectId,
            BasePrice = _original?.BasePrice,
            IsMandatory = _original?.IsMandatory ?? false,
            SortOrder = _original?.SortOrder ?? 1000,
            IsActive = _original?.IsActive ?? true,
            IsCustom = _original?.IsCustom ?? true
        };
        DialogResult = true;
    }
}
