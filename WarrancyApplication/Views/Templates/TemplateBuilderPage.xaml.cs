using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;

namespace WarrancyApplication.Views.Templates;

public partial class TemplateBuilderPage : ContentPage
{
    private List<TemplateField> _fields = new();
    private Guid? _templateId = null;
    private bool _isEditMode = false;

    public TemplateBuilderPage()
    {
        InitializeComponent();
    }

    public TemplateBuilderPage(Guid templateId) : this()
    {
        _templateId = templateId;
        _isEditMode = true;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        if (_isEditMode && _templateId.HasValue)
        {
            await LoadTemplateForEditingAsync(_templateId.Value);
        }
        
        UpdateEmptyState();
    }

    private async Task LoadTemplateForEditingAsync(Guid templateId)
    {
        try
        {
            Debug.WriteLine($"[TemplateBuilder] Loading template for editing: {templateId}");
            
            var authService = Services.AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            
            if (!userId.HasValue) return;

            var template = await TemplateRepository.GetTemplateAsync(templateId, userId.Value);
            
            if (template != null)
            {
                _templateId = template.Id;
                _isEditMode = true;
                
                PageTitle.Text = "Edit Template";
                SaveButtonLabel.Text = "Update Template";
                
                TemplateNameEntry.Text = template.Name;
                TemplateDescriptionEditor.Text = template.Description;
                
                _fields = template.Fields.OrderBy(f => f.Order).ToList();
                
                // Render all fields
                foreach (var field in _fields)
                {
                    AddInlineFieldCard(field);
                }
                
                UpdateFieldCount();
                Debug.WriteLine($"[TemplateBuilder] Loaded template with {_fields.Count} fields");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateBuilder] Error loading template: {ex.Message}");
            await DisplayAlert("Error", "Failed to load template.", "OK");
        }
    }

    private static readonly List<string> _fieldTypeDisplayNames = new()
    {
        "Text", "Text Area", "Number", "Date", "Yes/No",
        "Dropdown", "Email", "Phone", "URL", "Currency",
        "Image Upload", "File Upload"
    };

    private void OnAddFieldClicked(object sender, EventArgs e)
    {
        var field = new TemplateField
        {
            Id = Guid.NewGuid(),
            FieldName = $"field_{_fields.Count + 1}",
            FieldLabel = $"Field {_fields.Count + 1}",
            Type = FieldType.Text,
            IsRequired = false,
            Order = _fields.Count
        };

        _fields.Add(field);
        AddInlineFieldCard(field);
        UpdateFieldCount();
        UpdateEmptyState();
    }

    private void AddInlineFieldCard(TemplateField field)
    {
        var card = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 14 },
            StrokeThickness = 1,
            Padding = new Thickness(16, 14),
            Margin = new Thickness(0, 4),
            Stroke = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb("#35c9a84c"), 0),
                    new GradientStop(Color.FromArgb("#20e8d5a0"), 0.5f),
                    new GradientStop(Color.FromArgb("#35c9a84c"), 1)
                }, new Point(0, 0), new Point(1, 1)
            ),
            Background = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb("#C01a1040"), 0),
                    new GradientStop(Color.FromArgb("#B0180e35"), 0.5f),
                    new GradientStop(Color.FromArgb("#C01a1040"), 1)
                }, new Point(0, 0), new Point(1, 1)
            )
        };

        var mainStack = new StackLayout { Spacing = 10 };

        // ── Header row: field number badge + delete button ──
        var headerGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(GridLength.Star),
                new ColumnDefinition(GridLength.Auto)
            }
        };

        var fieldNumberLabel = new Label
        {
            Text = $"Field #{_fields.IndexOf(field) + 1}",
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#c9a84c"),
            VerticalOptions = LayoutOptions.Center
        };
        Grid.SetColumn(fieldNumberLabel, 0);

        var deleteButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#40c97070"),
            BackgroundColor = Color.FromArgb("#18c97070"),
            WidthRequest = 30,
            HeightRequest = 30,
            Content = new Label
            {
                Text = "✕",
                FontSize = 13,
                TextColor = Color.FromArgb("#c97070"),
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
        deleteButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(() => OnDeleteFieldInline(field, card))
        });
        Grid.SetColumn(deleteButton, 1);

        headerGrid.Children.Add(fieldNumberLabel);
        headerGrid.Children.Add(deleteButton);
        mainStack.Children.Add(headerGrid);

        // ── Gold shimmer separator ──
        mainStack.Children.Add(new Border
        {
            HeightRequest = 1,
            StrokeThickness = 0,
            Margin = new Thickness(0, 2),
            Background = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Colors.Transparent, 0),
                    new GradientStop(Color.FromArgb("#8a7340"), 0.15f),
                    new GradientStop(Color.FromArgb("#e8d5a0"), 0.5f),
                    new GradientStop(Color.FromArgb("#8a7340"), 0.85f),
                    new GradientStop(Colors.Transparent, 1)
                }, new Point(0, 0), new Point(1, 0)
            )
        });

        // ── Field Label entry ──
        mainStack.Children.Add(new Label
        {
            Text = "Label",
            FontSize = 12,
            TextColor = Color.FromArgb("#8a7d5a")
        });

        var labelEntry = new Entry
        {
            Text = field.FieldLabel,
            Placeholder = "Enter field label...",
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#e8d5a0"),
            PlaceholderColor = Color.FromArgb("#8a7d5a"),
            FontSize = 14
        };
        labelEntry.TextChanged += (s, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.NewTextValue))
            {
                field.FieldLabel = e.NewTextValue;
                field.FieldName = e.NewTextValue.ToLower().Replace(" ", "_");
            }
        };
        var labelEntryBorder = CreateGoldInputBorder();
        labelEntryBorder.Content = labelEntry;
        mainStack.Children.Add(labelEntryBorder);

        // ── Type picker + Required switch row ──
        var typeRequiredGrid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition(new GridLength(1, GridUnitType.Star)),
                new ColumnDefinition(GridLength.Auto)
            },
            ColumnSpacing = 12
        };

        // Type picker
        var typeStack = new StackLayout { Spacing = 4 };
        typeStack.Children.Add(new Label
        {
            Text = "Type",
            FontSize = 12,
            TextColor = Color.FromArgb("#8a7d5a")
        });

        var typePicker = new Picker
        {
            ItemsSource = _fieldTypeDisplayNames,
            SelectedItem = GetFieldTypeDisplay(field.Type),
            TextColor = Color.FromArgb("#e8d5a0"),
            BackgroundColor = Colors.Transparent,
            FontSize = 14,
            TitleColor = Color.FromArgb("#8a7d5a"),
            Title = "Select type"
        };

        // Dropdown options container (conditionally visible)
        var dropdownOptionsStack = new StackLayout
        {
            Spacing = 4,
            IsVisible = field.Type == FieldType.Dropdown
        };
        dropdownOptionsStack.Children.Add(new Label
        {
            Text = "Options (comma-separated)",
            FontSize = 12,
            TextColor = Color.FromArgb("#8a7d5a")
        });
        var dropdownEntry = new Entry
        {
            Text = field.Options?.DropdownValues != null
                ? string.Join(", ", field.Options.DropdownValues)
                : "",
            Placeholder = "Option 1, Option 2, Option 3",
            BackgroundColor = Colors.Transparent,
            TextColor = Color.FromArgb("#e8d5a0"),
            PlaceholderColor = Color.FromArgb("#8a7d5a"),
            FontSize = 13
        };
        dropdownEntry.TextChanged += (s, e) =>
        {
            field.Options ??= new FieldOptions();
            field.Options.DropdownValues = (e.NewTextValue ?? "")
                .Split(',')
                .Select(o => o.Trim())
                .Where(o => !string.IsNullOrEmpty(o))
                .ToList();
        };
        var dropdownEntryBorder = CreateGoldInputBorder();
        dropdownEntryBorder.Content = dropdownEntry;
        dropdownOptionsStack.Children.Add(dropdownEntryBorder);

        typePicker.SelectedIndexChanged += (s, e) =>
        {
            if (typePicker.SelectedIndex >= 0)
            {
                field.Type = ParseFieldType(_fieldTypeDisplayNames[typePicker.SelectedIndex]);
                dropdownOptionsStack.IsVisible = field.Type == FieldType.Dropdown;

                if (field.Type == FieldType.Dropdown && field.Options == null)
                {
                    field.Options = new FieldOptions { DropdownValues = new List<string>() };
                }
            }
        };

        var typePickerBorder = CreateGoldInputBorder();
        typePickerBorder.Padding = new Thickness(6, 0);
        typePickerBorder.Content = typePicker;
        typeStack.Children.Add(typePickerBorder);
        Grid.SetColumn(typeStack, 0);

        // Required switch
        var requiredStack = new StackLayout { Spacing = 4, VerticalOptions = LayoutOptions.End };
        requiredStack.Children.Add(new Label
        {
            Text = "Required",
            FontSize = 12,
            TextColor = Color.FromArgb("#8a7d5a"),
            HorizontalOptions = LayoutOptions.Center
        });
        var requiredSwitch = new Microsoft.Maui.Controls.Switch
        {
            IsToggled = field.IsRequired,
            ThumbColor = Color.FromArgb("#c9a84c"),
            OnColor = Color.FromArgb("#40c9a84c"),
            HorizontalOptions = LayoutOptions.Center
        };
        requiredSwitch.Toggled += (s, e) => field.IsRequired = e.Value;
        requiredStack.Children.Add(requiredSwitch);
        Grid.SetColumn(requiredStack, 1);

        typeRequiredGrid.Children.Add(typeStack);
        typeRequiredGrid.Children.Add(requiredStack);
        mainStack.Children.Add(typeRequiredGrid);

        // ── Dropdown options (shown conditionally) ──
        mainStack.Children.Add(dropdownOptionsStack);

        card.Content = mainStack;
        FieldsContainer.Children.Add(card);
    }

    /// <summary>
    /// Creates a reusable gold-bordered input container.
    /// </summary>
    private Border CreateGoldInputBorder()
    {
        return new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#30c9a84c"),
            Background = new LinearGradientBrush(
                new GradientStopCollection
                {
                    new GradientStop(Color.FromArgb("#15100a20"), 0),
                    new GradientStop(Color.FromArgb("#10181438"), 1)
                }, new Point(0, 0), new Point(1, 1)
            ),
            Padding = new Thickness(10, 4)
        };
    }

    private void OnDeleteFieldInline(TemplateField field, Border card)
    {
        _fields.Remove(field);
        FieldsContainer.Children.Remove(card);
        UpdateFieldCount();
        UpdateEmptyState();

        // Reorder remaining fields
        for (int i = 0; i < _fields.Count; i++)
        {
            _fields[i].Order = i;
        }

        // Refresh to update field numbers
        RefreshFieldCards();
    }

    private void RefreshFieldCards()
    {
        FieldsContainer.Children.Clear();
        foreach (var field in _fields.OrderBy(f => f.Order))
        {
            AddInlineFieldCard(field);
        }
    }

    private void UpdateFieldCount()
    {
        FieldCountLabel.Text = $"{_fields.Count} field{(_fields.Count == 1 ? "" : "s")}";
    }

    private void UpdateEmptyState()
    {
        EmptyState.IsVisible = _fields.Count == 0;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        // Validate
        if (string.IsNullOrWhiteSpace(TemplateNameEntry.Text))
        {
            await DisplayAlert("Validation Error", "Please enter a template name.", "OK");
            return;
        }

        if (_fields.Count == 0)
        {
            await DisplayAlert("Validation Error", "Please add at least one field.", "OK");
            return;
        }

        try
        {
            SaveButton.IsEnabled = false;
            SaveButtonLabel.Text = _isEditMode ? "Updating..." : "Saving...";

            var authService = Services.AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "User not authenticated.", "OK");
                return;
            }

            var template = new DocumentTemplate
            {
                Id = _templateId ?? Guid.NewGuid(),
                Name = TemplateNameEntry.Text.Trim(),
                Description = TemplateDescriptionEditor.Text?.Trim(),
                OwnerId = userId.Value,
                Fields = _fields.OrderBy(f => f.Order).ToList()
            };

            // Ensure all fields have the template ID
            foreach (var field in template.Fields)
            {
                field.TemplateId = template.Id;
            }

            if (_isEditMode)
            {
                var success = await TemplateRepository.UpdateTemplateAsync(template, userId.Value);
                if (success)
                {
                    await DisplayAlert("Success", "Template updated successfully!", "OK");
                    await Navigation.PopAsync();
                }
            }
            else
            {
                var created = await TemplateRepository.AddTemplateAsync(template, userId.Value);
                if (created != null)
                {
                    await DisplayAlert("Success", "Template created successfully!", "OK");
                    await Navigation.PopAsync();
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateBuilder] Error saving template: {ex.Message}");
            await DisplayAlert("Error", $"Failed to save template: {ex.Message}", "OK");
        }
        finally
        {
            SaveButton.IsEnabled = true;
            SaveButtonLabel.Text = _isEditMode ? "Update Template" : "Save Template";
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        var hasChanges = !string.IsNullOrWhiteSpace(TemplateNameEntry.Text) || _fields.Count > 0;
        
        if (hasChanges)
        {
            var confirm = await DisplayAlert(
                "Discard Changes",
                "Are you sure you want to discard your changes?",
                "Discard",
                "Continue Editing");

            if (!confirm) return;
        }

        await Navigation.PopAsync();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        var hasChanges = !string.IsNullOrWhiteSpace(TemplateNameEntry?.Text) || _fields.Count > 0;
        
        if (hasChanges)
        {
            var confirm = await DisplayAlert(
                "Discard Changes",
                "Are you sure you want to discard your changes?",
                "Discard",
                "Continue Editing");

            if (!confirm) return;
        }

        await Navigation.PopAsync();
    }

    private FieldType ParseFieldType(string typeString)
    {
        return typeString switch
        {
            "Text" => FieldType.Text,
            "Text Area" => FieldType.TextArea,
            "Number" => FieldType.Number,
            "Date" => FieldType.Date,
            "Boolean (Yes/No)" => FieldType.Boolean,
            "Dropdown" => FieldType.Dropdown,
            "Email" => FieldType.Email,
            "Phone" => FieldType.Phone,
            "URL" => FieldType.Url,
            "Currency" => FieldType.Currency,
            "Image Upload" => FieldType.Image,
            "File Upload" => FieldType.File,
            _ => FieldType.Text
        };
    }

    private string GetFieldTypeDisplay(FieldType type)
    {
        return type switch
        {
            FieldType.Text => "Text",
            FieldType.TextArea => "Text Area",
            FieldType.Number => "Number",
            FieldType.Date => "Date",
            FieldType.Dropdown => "Dropdown",
            FieldType.MultiSelect => "Multi-Select",
            FieldType.Boolean => "Yes/No",
            FieldType.Email => "Email",
            FieldType.Phone => "Phone",
            FieldType.Url => "URL",
            FieldType.Currency => "Currency",
            FieldType.Image => "Image Upload",
            FieldType.File => "File Upload",
            _ => "Text"
        };
    }
}
