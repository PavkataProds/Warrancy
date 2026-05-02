using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Templates;

public partial class TemplateBuilderPage : ContentPage
{
    private List<TemplateField> _fields = new();
    private Guid? _templateId = null;
    private bool _isEditMode = false;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    // Snapshot of original values for change detection in edit mode
    private string? _originalName;
    private string? _originalDescription;
    private int _originalFieldCount = -1;

    public TemplateBuilderPage()
    {
        InitializeComponent();
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        PageTitle.Text = _isEditMode ? _loc["Builder_EditTitle"] : _loc["Builder_Title"];
        BuilderSubtitleLabel.Text = _loc["Builder_Subtitle"];
        TemplateInfoLabel.Text = _loc["Builder_InfoSection"];
        TemplateNameLabel.Text = _loc["Builder_NameLabel"];
        TemplateNameEntry.Placeholder = _loc["Builder_NamePlaceholder"];
        TemplateDescLabel.Text = _loc["Builder_DescLabel"];
        TemplateDescriptionEditor.Placeholder = _loc["Builder_DescPlaceholder"];
        TemplateFieldsLabel.Text = _loc["Builder_FieldsSection"];
        AddFieldLabel.Text = _loc["Builder_AddField"];
        NoFieldsTitleLabel.Text = _loc["Builder_NoFields"];
        NoFieldsSubLabel.Text = _loc["Builder_NoFieldsSub"];
        SaveButtonLabel.Text = _isEditMode ? _loc["Builder_Update"] : _loc["Builder_Save"];
        UpdateFieldCount();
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
                
                PageTitle.Text = _loc["Builder_EditTitle"];
                SaveButtonLabel.Text = _loc["Builder_Update"];
                
                TemplateNameEntry.Text = template.Name;
                TemplateDescriptionEditor.Text = template.Description;
                
                _fields = template.Fields.OrderBy(f => f.Order).ToList();

                // Snapshot originals for change detection
                _originalName = template.Name;
                _originalDescription = template.Description ?? "";
                _originalFieldCount = _fields.Count;
                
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
            await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc["Builder_LoadError"], _loc["Alert_OK"]);
        }
    }

    private static readonly List<FieldType> _fieldTypes = new()
    {
        FieldType.Text, FieldType.TextArea, FieldType.Number, FieldType.Date, FieldType.Boolean,
        FieldType.Dropdown, FieldType.Email, FieldType.Phone, FieldType.Url, FieldType.Currency,
        FieldType.Image, FieldType.File
    };

    private List<string> GetLocalizedFieldTypeNames() => new List<string>
    {
        _loc["Builder_Type_Text"], _loc["Builder_Type_TextArea"], _loc["Builder_Type_Number"],
        _loc["Builder_Type_Date"], _loc["Builder_Type_YesNo"], _loc["Builder_Type_Dropdown"],
        _loc["Builder_Type_Email"], _loc["Builder_Type_Phone"], _loc["Builder_Type_URL"],
        _loc["Builder_Type_Currency"], _loc["Builder_Type_ImageUpload"], _loc["Builder_Type_FileUpload"]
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

        // Scroll to the new card, then pulse the type picker so user sees it
        var addedCard = FieldsContainer.Children.LastOrDefault() as Border;
        if (addedCard != null)
            _ = ScrollThenPulseAsync(addedCard);
    }

    private async Task ScrollThenPulseAsync(Border card)
    {
        // Wait for iOS layout to fully measure the newly-added card before scrolling
        await Task.Delay(250);
        // Use coordinate-based scroll to avoid iOS horizontal displacement bug with element-based ScrollToAsync
        await FieldsScrollView.ScrollToAsync(0, FieldsScrollView.ContentSize.Height, animated: true);
        // Find the type picker border (3rd child of the main stack: separator, label-entry, typeRequiredGrid)
        // typePickerBorder is the first child of the typeStack which is column 0 of typeRequiredGrid
        if (card.Content is StackLayout mainStack)
        {
            var typeGrid = mainStack.Children.OfType<Grid>().LastOrDefault();
            if (typeGrid?.Children[0] is StackLayout typeStack)
            {
                var typePickerBorder = typeStack.Children.OfType<Border>().FirstOrDefault();
                if (typePickerBorder != null)
                    await PulseTypePickerAsync(typePickerBorder);
            }
        }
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
            Text = _loc.Get("Builder_FieldLabel", _fields.IndexOf(field) + 1),
            FontSize = 13,
            FontAttributes = FontAttributes.Bold,
            TextColor = Color.FromArgb("#c9a84c"),
            VerticalOptions = LayoutOptions.Center
        };
        Grid.SetColumn(fieldNumberLabel, 0);

        var deleteButton = new Border
        {
            WidthRequest = 34,
            HeightRequest = 34,
            StrokeShape = new RoundRectangle { CornerRadius = 17 },
            StrokeThickness = 1.5,
            Stroke = Color.FromArgb("#55ffffff"),
            HorizontalOptions = LayoutOptions.End,
            VerticalOptions = LayoutOptions.Center,
            Shadow = new Shadow
            {
                Brush = Colors.Black,
                Offset = new Point(0, 2),
                Radius = 8,
                Opacity = 0.4f
            }
        };
        deleteButton.Background = new LinearGradientBrush
        {
            StartPoint = new Point(0, 0),
            EndPoint = new Point(1, 1),
            GradientStops = new GradientStopCollection
            {
                new GradientStop { Color = Color.FromArgb("#30ffffff"), Offset = 0.0f },
                new GradientStop { Color = Color.FromArgb("#20ffffff"), Offset = 1.0f }
            }
        };
        deleteButton.Content = new Microsoft.Maui.Controls.Shapes.Path
        {
            Data = (Geometry)new PathGeometryConverter().ConvertFromInvariantString("M 8,8 L 16,16 M 16,8 L 8,16"),
            Stroke = Colors.White,
            StrokeThickness = 2.5,
            StrokeLineCap = PenLineCap.Round,
            HorizontalOptions = LayoutOptions.Center,
            VerticalOptions = LayoutOptions.Center,
            Aspect = Stretch.Uniform,
            HeightRequest = 12,
            WidthRequest = 12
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
            Text = _loc["Builder_FieldLabelName"],
            FontSize = 12,
            TextColor = Color.FromArgb("#8a7d5a")
        });

        var labelEntry = new Entry
        {
            Text = field.FieldLabel,
            Placeholder = _loc["Builder_FieldPlaceholder"],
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
            Text = _loc["Builder_FieldType"],
            FontSize = 12,
            TextColor = Color.FromArgb("#8a7d5a")
        });

        var typePicker = new Picker
        {
            ItemsSource = GetLocalizedFieldTypeNames(),
            SelectedIndex = _fieldTypes.IndexOf(field.Type),
            TextColor = Color.FromArgb("#e8d5a0"),
            BackgroundColor = Colors.Transparent,
            FontSize = 14,
            TitleColor = Color.FromArgb("#8a7d5a"),
            Title = _loc["Builder_SelectType"]
        };

        // Dropdown options container (conditionally visible)
        var dropdownOptionsStack = new StackLayout
        {
            Spacing = 4,
            IsVisible = field.Type == FieldType.Dropdown
        };
        dropdownOptionsStack.Children.Add(new Label
        {
            Text = _loc["Builder_OptionsLabel"],
            FontSize = 12,
            TextColor = Color.FromArgb("#8a7d5a")
        });
        var dropdownEntry = new Entry
        {
            Text = field.Options?.DropdownValues != null
                ? string.Join(", ", field.Options.DropdownValues)
                : "",
            Placeholder = _loc["Builder_OptionsPlaceholder"],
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
                field.Type = _fieldTypes[typePicker.SelectedIndex];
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
            Text = _loc["Builder_Required"],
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

    private static async Task PulseTypePickerAsync(Border border)
    {
        await Task.Delay(400); // let the card finish appearing
        border.Stroke = Color.FromArgb("#c9a84c"); // brighten to full gold
        await border.ScaleTo(1.04, 280, Easing.SinOut);
        await border.ScaleTo(1.0, 380, Easing.SinIn);
        await Task.Delay(80);
        border.Stroke = Color.FromArgb("#30c9a84c"); // restore subtle gold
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
        FieldCountLabel.Text = _fields.Count == 1 ? _loc["Builder_FieldCountSingle"] : _loc.Get("Builder_FieldCount", _fields.Count);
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
            await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc["Builder_ValidationName"], _loc["Alert_OK"]);
            return;
        }

        if (_fields.Count == 0)
        {
            await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc["Builder_ValidationField"], _loc["Alert_OK"]);
            return;
        }

        try
        {
            SaveButton.IsEnabled = false;
            SaveButtonLabel.Text = _isEditMode ? _loc["Builder_Updating"] : _loc["Builder_Saving"];

            var authService = Services.AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            
            if (!userId.HasValue)
            {
                await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc["Builder_ErrorAuth"], _loc["Alert_OK"]);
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
                    await this.ShowStyledAlertAsync(_loc["Alert_Success"], _loc["Builder_UpdatedSuccess"], _loc["Alert_OK"]);
                    await Navigation.PopAsync();
                }
            }
            else
            {
                var created = await TemplateRepository.AddTemplateAsync(template, userId.Value);
                if (created != null)
                {
                    await this.ShowStyledAlertAsync(_loc["Alert_Success"], _loc["Builder_CreatedSuccess"], _loc["Alert_OK"]);
                    await Navigation.PopAsync();
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateBuilder] Error saving template: {ex.Message}");
            await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc.Get("Builder_SaveError", ex.Message), _loc["Alert_OK"]);
        }
        finally
        {
            SaveButton.IsEnabled = true;
            SaveButtonLabel.Text = _isEditMode ? _loc["Builder_Update"] : _loc["Builder_Save"];
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        bool hasChanges;
        if (_isEditMode && _originalFieldCount >= 0)
            hasChanges = (TemplateNameEntry.Text?.Trim() != _originalName?.Trim())
                      || ((TemplateDescriptionEditor.Text?.Trim() ?? "") != (_originalDescription?.Trim() ?? ""))
                      || _fields.Count != _originalFieldCount;
        else
            hasChanges = !string.IsNullOrWhiteSpace(TemplateNameEntry.Text) || _fields.Count > 0;

        if (hasChanges)
        {
#if ANDROID
            var modal = new TemplateConfirmModal(
                _loc["Builder_DiscardTitle"],
                _loc["Builder_DiscardMsg"],
                _loc["Builder_Discard"],
                _loc["Builder_ContinueEditing"]);
            await Navigation.PushModalAsync(modal, false);
            while (Navigation.ModalStack.Contains(modal))
                await Task.Delay(50);
            if (!modal.WasConfirmed) return;
#else
            var confirm = await this.ShowStyledConfirmAsync(
                _loc["Builder_DiscardTitle"],
                _loc["Builder_DiscardMsg"],
                _loc["Builder_Discard"],
                _loc["Builder_ContinueEditing"],
                isDangerous: true);
            if (!confirm) return;
#endif
        }

        await Navigation.PopAsync();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        bool hasChanges;
        if (_isEditMode && _originalFieldCount >= 0)
            hasChanges = (TemplateNameEntry?.Text?.Trim() != _originalName?.Trim())
                      || ((TemplateDescriptionEditor?.Text?.Trim() ?? "") != (_originalDescription?.Trim() ?? ""))
                      || _fields.Count != _originalFieldCount;
        else
            hasChanges = !string.IsNullOrWhiteSpace(TemplateNameEntry?.Text) || _fields.Count > 0;

        if (hasChanges)
        {
#if ANDROID
            var modal = new TemplateConfirmModal(
                _loc["Builder_DiscardTitle"],
                _loc["Builder_DiscardMsg"],
                _loc["Builder_Discard"],
                _loc["Builder_ContinueEditing"]);
            await Navigation.PushModalAsync(modal, false);
            while (Navigation.ModalStack.Contains(modal))
                await Task.Delay(50);
            if (!modal.WasConfirmed) return;
#else
            var confirm = await this.ShowStyledConfirmAsync(
                _loc["Builder_DiscardTitle"],
                _loc["Builder_DiscardMsg"],
                _loc["Builder_Discard"],
                _loc["Builder_ContinueEditing"],
                isDangerous: true);
            if (!confirm) return;
#endif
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
