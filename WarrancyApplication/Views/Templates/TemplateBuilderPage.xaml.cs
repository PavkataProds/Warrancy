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

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        // TODO: If editing existing template, _templateId should be set via constructor
        // For now, we only support creating new templates when navigating without Shell
        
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
                    AddFieldCard(field);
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

    private async void OnAddFieldClicked(object sender, EventArgs e)
    {
        var fieldName = await DisplayPromptAsync(
            "New Field",
            "Enter field name:",
            placeholder: "e.g., Serial Number");

        if (string.IsNullOrWhiteSpace(fieldName))
            return;

        // Check for duplicate names
        if (_fields.Any(f => f.FieldName.Equals(fieldName, StringComparison.OrdinalIgnoreCase)))
        {
            await DisplayAlert("Duplicate Field", "A field with this name already exists.", "OK");
            return;
        }

        var fieldLabel = await DisplayPromptAsync(
            "Field Label",
            "Enter display label:",
            initialValue: fieldName,
            placeholder: "What users will see");

        if (string.IsNullOrWhiteSpace(fieldLabel))
            fieldLabel = fieldName;

        var fieldType = await DisplayActionSheet(
            "Select Field Type",
            "Cancel",
            null,
            "Text",
            "Text Area",
            "Number",
            "Date",
            "Boolean (Yes/No)",
            "Dropdown",
            "Email",
            "Phone",
            "URL",
            "Currency",
            "Image Upload",
            "File Upload");

        if (fieldType == "Cancel" || string.IsNullOrEmpty(fieldType))
            return;

        var isRequired = await DisplayAlert(
            "Required Field",
            "Is this field required?",
            "Yes",
            "No");

        var newField = new TemplateField
        {
            Id = Guid.NewGuid(),
            FieldName = fieldName,
            FieldLabel = fieldLabel,
            Type = ParseFieldType(fieldType),
            IsRequired = isRequired,
            Order = _fields.Count
        };

        // Handle dropdown options
        if (newField.Type == FieldType.Dropdown)
        {
            var options = await DisplayPromptAsync(
                "Dropdown Options",
                "Enter options separated by commas:",
                placeholder: "Option 1, Option 2, Option 3");

            if (!string.IsNullOrWhiteSpace(options))
            {
                newField.Options = new FieldOptions
                {
                    DropdownValues = options.Split(',').Select(o => o.Trim()).ToList()
                };
            }
        }

        _fields.Add(newField);
        AddFieldCard(newField);
        UpdateFieldCount();
        UpdateEmptyState();
    }

    private void AddFieldCard(TemplateField field)
    {
        var card = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 12 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#3d4f6a"),
            Padding = new Thickness(14),
            Margin = new Thickness(0, 4),
            BackgroundColor = Color.FromArgb("#1a2332")
        };

        var grid = new Grid
        {
            ColumnDefinitions =
            {
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) },
                new ColumnDefinition { Width = GridLength.Auto },
                new ColumnDefinition { Width = GridLength.Auto }
            },
            ColumnSpacing = 10
        };

        // Field info
        var infoStack = new StackLayout
        {
            Spacing = 4
        };

        var nameLabel = new Label
        {
            Text = field.FieldLabel,
            FontSize = 15,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#f0f4ff")
        };

        var detailsLabel = new Label
        {
            TextColor = Color.FromArgb("#a0aec0"),
            FontSize = 12
        };
        detailsLabel.FormattedText = new FormattedString();
        detailsLabel.FormattedText.Spans.Add(new Span
        {
            Text = $"{GetFieldTypeDisplay(field.Type)}",
            TextColor = Color.FromArgb("#10b981"),
            FontAttributes = FontAttributes.Bold
        });
        detailsLabel.FormattedText.Spans.Add(new Span
        {
            Text = field.IsRequired ? " • Required" : " • Optional",
            TextColor = Color.FromArgb("#a0aec0")
        });

        infoStack.Children.Add(nameLabel);
        infoStack.Children.Add(detailsLabel);

        Grid.SetColumn(infoStack, 0);
        grid.Children.Add(infoStack);

        // Edit button
        var editButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#4c5d7a"),
            BackgroundColor = Color.FromArgb("#2a3648"),
            WidthRequest = 36,
            HeightRequest = 36,
            Content = new Label
            {
                Text = "??",
                FontSize = 16,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
        editButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await OnEditFieldClicked(field))
        });
        Grid.SetColumn(editButton, 1);
        grid.Children.Add(editButton);

        // Delete button
        var deleteButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#dc2626"),
            BackgroundColor = Color.FromArgb("#7f1d1d"),
            WidthRequest = 36,
            HeightRequest = 36,
            Content = new Label
            {
                Text = "???",
                FontSize = 16,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };
        deleteButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await OnDeleteFieldClicked(field, card))
        });
        Grid.SetColumn(deleteButton, 2);
        grid.Children.Add(deleteButton);

        card.Content = grid;
        FieldsContainer.Children.Add(card);
    }

    private async Task OnEditFieldClicked(TemplateField field)
    {
        var action = await DisplayActionSheet(
            $"Edit '{field.FieldLabel}'",
            "Cancel",
            null,
            "Change Label",
            "Toggle Required",
            field.Type == FieldType.Dropdown ? "Edit Options" : null);

        switch (action)
        {
            case "Change Label":
                var newLabel = await DisplayPromptAsync(
                    "Edit Label",
                    "Enter new label:",
                    initialValue: field.FieldLabel);
                if (!string.IsNullOrWhiteSpace(newLabel))
                {
                    field.FieldLabel = newLabel;
                    RefreshFieldCards();
                }
                break;

            case "Toggle Required":
                field.IsRequired = !field.IsRequired;
                RefreshFieldCards();
                break;

            case "Edit Options":
                if (field.Type == FieldType.Dropdown && field.Options != null)
                {
                    var currentOptions = string.Join(", ", field.Options.DropdownValues ?? new List<string>());
                    var newOptions = await DisplayPromptAsync(
                        "Edit Options",
                        "Enter options separated by commas:",
                        initialValue: currentOptions);
                    if (!string.IsNullOrWhiteSpace(newOptions))
                    {
                        field.Options.DropdownValues = newOptions.Split(',').Select(o => o.Trim()).ToList();
                    }
                }
                break;
        }
    }

    private async Task OnDeleteFieldClicked(TemplateField field, Border card)
    {
        var confirm = await DisplayAlert(
            "Delete Field",
            $"Remove '{field.FieldLabel}' from template?",
            "Delete",
            "Cancel");

        if (confirm)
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
        }
    }

    private void RefreshFieldCards()
    {
        FieldsContainer.Children.Clear();
        foreach (var field in _fields.OrderBy(f => f.Order))
        {
            AddFieldCard(field);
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
