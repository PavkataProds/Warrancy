using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Shapes;
using Microsoft.Maui.Graphics;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Edit;

public partial class EditTemplatedDocumentPage : ContentPage
{
    private readonly Func<TemplatedDocument, Task<bool>> _onUpdate;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private readonly TemplatedDocument _existingDocument;
    private DocumentTemplate? _template;
    private readonly Dictionary<Guid, View> _fieldControls = new();
    private readonly Dictionary<Guid, string> _uploadedUrls = new();
    private readonly Dictionary<Guid, string> _originalUrls = new();
    private bool _isSaving;

    public EditTemplatedDocumentPage(TemplatedDocument document, Func<TemplatedDocument, Task<bool>> onUpdateCallback)
    {
        InitializeComponent();
        _existingDocument = document ?? throw new ArgumentNullException(nameof(document));
        _onUpdate = onUpdateCallback ?? throw new ArgumentNullException(nameof(onUpdateCallback));
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();

        TitleEntry.Text = _existingDocument.Title;
        PageTitleLabel.Text = $"Edit {_existingDocument.TemplateName}";
        TemplateNameLabel.Text = $"Template: {_existingDocument.TemplateName}";

        _ = LoadTemplateAndGenerateForm();
    }

    private async Task LoadTemplateAndGenerateForm()
    {
        try
        {
            if (_existingDocument.TemplateId.HasValue)
            {
                var userId = await _authService.GetUserIdAsync();
                if (userId.HasValue)
                {
                    _template = await TemplateRepository.GetTemplateAsync(_existingDocument.TemplateId.Value, userId.Value);
                }
            }

            MainThread.BeginInvokeOnMainThread(() =>
            {
                if (_template != null)
                {
                    GenerateFormFields();
                }
                else
                {
                    GenerateFieldsFromValues();
                }
            });
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Error loading template: {ex.Message}");
            MainThread.BeginInvokeOnMainThread(GenerateFieldsFromValues);
        }
    }

    private void GenerateFormFields()
    {
        FormContainer.Children.Clear();
        _fieldControls.Clear();

        foreach (var field in _template!.Fields.OrderBy(f => f.Order))
        {
            var fieldContainer = new StackLayout { Spacing = 6 };

            var labelText = field.FieldLabel + (field.IsRequired ? " *" : "");
            fieldContainer.Children.Add(new Label
            {
                Text = labelText,
                FontSize = 12,
                TextColor = Color.FromArgb("#94a3b8")
            });

            // Get existing value
            string? existingValue = null;
            if (_existingDocument.FieldValues?.TryGetValue(field.Id.ToString(), out var val) == true)
            {
                existingValue = val?.ToString();
            }

            var inputBorder = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 22 },
                StrokeThickness = 1,
                Stroke = Color.FromArgb("#3d2a6b"),
                Padding = field.Type == FieldType.TextArea ? new Thickness(16, 10) : new Thickness(16, 0),
                HeightRequest = field.Type == FieldType.TextArea ? -1 : 48,
                Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop { Color = Color.FromArgb("#12ffffff"), Offset = 0.0f },
                        new GradientStop { Color = Color.FromArgb("#08ffffff"), Offset = 1.0f }
                    }
                }
            };

            View control = field.Type switch
            {
                FieldType.Text or FieldType.Email or FieldType.Phone or FieldType.Url => CreateEntry(field, existingValue),
                FieldType.TextArea => CreateEditor(field, existingValue),
                FieldType.Number or FieldType.Currency => CreateNumericEntry(field, existingValue),
                FieldType.Date => CreateDatePicker(field, existingValue),
                FieldType.Boolean => CreateSwitch(field, existingValue),
                FieldType.Dropdown => CreatePicker(field, existingValue),
                FieldType.Image => CreateImageUpload(field, existingValue),
                FieldType.File => CreateFileUpload(field, existingValue),
                _ => CreateEntry(field, existingValue)
            };

            if (control is StackLayout switchRow && field.Type == FieldType.Boolean)
            {
                fieldContainer.Children.Add(switchRow);
            }
            else if (field.Type == FieldType.Image || field.Type == FieldType.File)
            {
                fieldContainer.Children.Add(control);
            }
            else
            {
                inputBorder.Content = control;
                fieldContainer.Children.Add(inputBorder);
            }

            _fieldControls[field.Id] = control;
            FormContainer.Children.Add(fieldContainer);
        }
    }

    private void GenerateFieldsFromValues()
    {
        FormContainer.Children.Clear();
        _fieldControls.Clear();

        if (_existingDocument.FieldValues == null || !_existingDocument.FieldValues.Any())
        {
            FormContainer.Children.Add(new Label
            {
                Text = "No field data available for this document.\nThe original template may have been deleted.",
                FontSize = 14,
                TextColor = Color.FromArgb("#94a3b8"),
                HorizontalOptions = LayoutOptions.Center,
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(0, 20)
            });
            return;
        }

        foreach (var kvp in _existingDocument.FieldValues)
        {
            var fieldContainer = new StackLayout { Spacing = 6 };

            fieldContainer.Children.Add(new Label
            {
                Text = kvp.Key,
                FontSize = 12,
                TextColor = Color.FromArgb("#94a3b8")
            });

            var inputBorder = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 22 },
                StrokeThickness = 1,
                Stroke = Color.FromArgb("#3d2a6b"),
                Padding = new Thickness(16, 0),
                HeightRequest = 48,
                Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop { Color = Color.FromArgb("#12ffffff"), Offset = 0.0f },
                        new GradientStop { Color = Color.FromArgb("#08ffffff"), Offset = 1.0f }
                    }
                }
            };

            var entry = new Entry
            {
                Text = kvp.Value?.ToString() ?? "",
                BackgroundColor = Colors.Transparent,
                PlaceholderColor = Color.FromArgb("#64748b"),
                TextColor = Color.FromArgb("#e0e7ff"),
                FontSize = 14
            };

            inputBorder.Content = entry;
            fieldContainer.Children.Add(inputBorder);

            if (Guid.TryParse(kvp.Key, out var fieldId))
            {
                _fieldControls[fieldId] = entry;
            }

            FormContainer.Children.Add(fieldContainer);
        }
    }

    private Entry CreateEntry(TemplateField field, string? existingValue)
    {
        var keyboard = field.Type switch
        {
            FieldType.Email => Keyboard.Email,
            FieldType.Phone => Keyboard.Telephone,
            FieldType.Url => Keyboard.Url,
            _ => Keyboard.Default
        };

        return new Entry
        {
            Placeholder = field.Options?.Placeholder ?? field.FieldLabel,
            BackgroundColor = Colors.Transparent,
            PlaceholderColor = Color.FromArgb("#64748b"),
            TextColor = Color.FromArgb("#e0e7ff"),
            FontSize = 14,
            Keyboard = keyboard,
            Text = existingValue ?? field.DefaultValue ?? ""
        };
    }

    private Editor CreateEditor(TemplateField field, string? existingValue)
    {
        return new Editor
        {
            Placeholder = field.Options?.Placeholder ?? field.FieldLabel,
            BackgroundColor = Colors.Transparent,
            PlaceholderColor = Color.FromArgb("#64748b"),
            TextColor = Color.FromArgb("#e0e7ff"),
            FontSize = 14,
            HeightRequest = 80,
            AutoSize = EditorAutoSizeOption.TextChanges,
            Text = existingValue ?? field.DefaultValue ?? ""
        };
    }

    private Entry CreateNumericEntry(TemplateField field, string? existingValue)
    {
        return new Entry
        {
            Placeholder = field.Options?.Placeholder ?? field.FieldLabel,
            BackgroundColor = Colors.Transparent,
            PlaceholderColor = Color.FromArgb("#64748b"),
            TextColor = Color.FromArgb("#e0e7ff"),
            FontSize = 14,
            Keyboard = Keyboard.Numeric,
            Text = existingValue ?? field.DefaultValue ?? ""
        };
    }

    private DatePicker CreateDatePicker(TemplateField field, string? existingValue)
    {
        var date = DateTime.Today;
        if (!string.IsNullOrEmpty(existingValue) && DateTime.TryParse(existingValue, out var parsed))
        {
            date = parsed;
        }
        else if (!string.IsNullOrEmpty(field.DefaultValue) && DateTime.TryParse(field.DefaultValue, out var defaultDate))
        {
            date = defaultDate;
        }

        return new DatePicker
        {
            TextColor = Color.FromArgb("#e0e7ff"),
            BackgroundColor = Colors.Transparent,
            FontSize = 14,
            Date = date
        };
    }

    private StackLayout CreateSwitch(TemplateField field, string? existingValue)
    {
        var isToggled = false;
        if (!string.IsNullOrEmpty(existingValue))
            bool.TryParse(existingValue, out isToggled);
        else if (!string.IsNullOrEmpty(field.DefaultValue))
            bool.TryParse(field.DefaultValue, out isToggled);

        var row = new StackLayout
        {
            Orientation = StackOrientation.Horizontal,
            Spacing = 10
        };
        var sw = new Switch
        {
            OnColor = Color.FromArgb("#10b981"),
            ThumbColor = Color.FromArgb("#e0e7ff"),
            IsToggled = isToggled
        };
        row.Children.Add(sw);
        row.Children.Add(new Label
        {
            Text = field.FieldLabel,
            FontSize = 14,
            TextColor = Color.FromArgb("#e0e7ff"),
            VerticalOptions = LayoutOptions.Center
        });

        _fieldControls[field.Id] = sw;
        return row;
    }

    private Picker CreatePicker(TemplateField field, string? existingValue)
    {
        var picker = new Picker
        {
            TextColor = Color.FromArgb("#e0e7ff"),
            FontSize = 14,
            Title = field.Options?.Placeholder ?? "Select..."
        };

        if (field.Options?.DropdownValues != null)
        {
            foreach (var val in field.Options.DropdownValues)
                picker.Items.Add(val);
        }

        var selectedValue = existingValue ?? field.DefaultValue;
        if (!string.IsNullOrEmpty(selectedValue))
        {
            var idx = picker.Items.IndexOf(selectedValue);
            if (idx >= 0) picker.SelectedIndex = idx;
        }

        return picker;
    }

    private Dictionary<string, object> CollectFieldValues()
    {
        var values = new Dictionary<string, object>();

        if (_template != null)
        {
            foreach (var field in _template.Fields)
            {
                if (!_fieldControls.TryGetValue(field.Id, out var control))
                    continue;

                object? value = control switch
                {
                    Entry entry => entry.Text,
                    Editor editor => editor.Text,
                    DatePicker dp => dp.Date.ToString("o"),
                    Switch sw => sw.IsToggled,
                    Picker picker => picker.SelectedItem?.ToString(),
                    _ => null
                };

                // For image/file upload fields, get the uploaded URL from tracking dictionary
                if (_uploadedUrls.TryGetValue(field.Id, out var uploadedUrl))
                {
                    value = uploadedUrl;
                }

                if (value != null)
                    values[field.Id.ToString()] = value;
            }
        }
        else if (_existingDocument.FieldValues != null)
        {
            foreach (var kvp in _existingDocument.FieldValues)
            {
                if (Guid.TryParse(kvp.Key, out var fieldId) && _fieldControls.TryGetValue(fieldId, out var control))
                {
                    if (control is Entry entry)
                        values[kvp.Key] = entry.Text ?? "";
                }
                else
                {
                    values[kvp.Key] = kvp.Value;
                }
            }
        }

        return values;
    }

    private StackLayout CreateImageUpload(TemplateField field, string? existingValue)
    {
        var container = new StackLayout { Spacing = 10 };

        // Preview image
        var previewBorder = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 16 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#2d1f5e"),
            HeightRequest = 180,
            BackgroundColor = Color.FromArgb("#0a0e1a"),
            IsVisible = false
        };
        var previewImage = new Image { Aspect = Aspect.AspectFill };
        previewBorder.Content = previewImage;
        container.Children.Add(previewBorder);

        var statusLabel = new Label
        {
            Text = "No image selected",
            FontSize = 12,
            TextColor = Color.FromArgb("#94a3b8"),
            HorizontalOptions = LayoutOptions.Center
        };
        container.Children.Add(statusLabel);

        // Pre-populate with existing value
        if (!string.IsNullOrEmpty(existingValue))
        {
            _uploadedUrls[field.Id] = existingValue;
            _originalUrls[field.Id] = existingValue;
            previewBorder.IsVisible = true;
            statusLabel.Text = "Current image";
            _ = ResolveAndSetImageAsync(previewImage, existingValue);
        }

        // Camera + Gallery buttons in 2-column grid
        var buttonsGrid = new Grid
        {
            ColumnDefinitions = new ColumnDefinitionCollection
            {
                new ColumnDefinition { Width = GridLength.Star },
                new ColumnDefinition { Width = GridLength.Star }
            },
            ColumnSpacing = 8
        };

        Border MakeActionButton(string icon, string label, string gradientStart, string gradientEnd) =>
            new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 22 },
                StrokeThickness = 1,
                Stroke = Color.FromArgb("#3d2a6b"),
                Padding = Thickness.Zero,
                HeightRequest = 60,
                Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops = new GradientStopCollection
                    {
                        new GradientStop { Color = Color.FromArgb(gradientStart), Offset = 0.0f },
                        new GradientStop { Color = Color.FromArgb(gradientEnd), Offset = 1.0f }
                    }
                },
                Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb(gradientStart)), Offset = new Point(0, 4), Radius = 10, Opacity = 0.4f },
                Content = new VerticalStackLayout
                {
                    HorizontalOptions = LayoutOptions.Center,
                    VerticalOptions = LayoutOptions.Center,
                    Spacing = 4,
                    Children =
                    {
                        new Image { Source = icon, WidthRequest = 22, HeightRequest = 22, HorizontalOptions = LayoutOptions.Center },
                        new Label { Text = label, FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, HorizontalOptions = LayoutOptions.Center }
                    }
                }
            };

        var cameraButton = MakeActionButton("camera.png", "Camera", "#4f46e5", "#312e81");
        cameraButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await CaptureImageForField(field, previewImage, previewBorder, statusLabel))
        });

        var galleryButton = MakeActionButton("photo.png", "Gallery", "#4f46e5", "#312e81");
        galleryButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await PickImageForField(field, previewImage, previewBorder, statusLabel))
        });

        buttonsGrid.Add(cameraButton, 0, 0);
        buttonsGrid.Add(galleryButton, 1, 0);
        container.Children.Add(buttonsGrid);

        // Loading indicator
        var loadingStack = new VerticalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.Center, IsVisible = false };
        loadingStack.Children.Add(new ActivityIndicator { IsRunning = true, Color = Color.FromArgb("#818cf8"), HeightRequest = 30, WidthRequest = 30 });
        loadingStack.Children.Add(new Label { Text = "Uploading image...", FontSize = 12, TextColor = Color.FromArgb("#94a3b8"), HorizontalOptions = LayoutOptions.Center });
        container.Children.Add(loadingStack);

        // Remove button
        var removeButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#4a1f1f"),
            Padding = Thickness.Zero,
            HeightRequest = 48,
            IsVisible = !string.IsNullOrEmpty(existingValue),
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop { Color = Color.FromArgb("#2d1515"), Offset = 0.0f },
                    new GradientStop { Color = Color.FromArgb("#1a0d0d"), Offset = 1.0f }
                }
            },
            Content = new Label { Text = "Remove Image", FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#f87171"), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        removeButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await RemoveUploadForField(field, previewImage, previewBorder, statusLabel, removeButton, "No image selected"))
        });
        container.Children.Add(removeButton);

        _fieldControls[field.Id] = container;
        return container;
    }

    private StackLayout CreateFileUpload(TemplateField field, string? existingValue)
    {
        var container = new StackLayout { Spacing = 10 };

        var statusLabel = new Label
        {
            Text = "No file selected",
            FontSize = 12,
            TextColor = Color.FromArgb("#94a3b8"),
            HorizontalOptions = LayoutOptions.Center
        };
        container.Children.Add(statusLabel);

        // Pre-populate with existing value
        if (!string.IsNullOrEmpty(existingValue))
        {
            _uploadedUrls[field.Id] = existingValue;
            _originalUrls[field.Id] = existingValue;
            statusLabel.Text = "Current file attached";
        }

        // Pick File button (full width)
        var pickButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#3d2a6b"),
            Padding = Thickness.Zero,
            HeightRequest = 60,
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop { Color = Color.FromArgb("#4f46e5"), Offset = 0.0f },
                    new GradientStop { Color = Color.FromArgb("#312e81"), Offset = 1.0f }
                }
            },
            Shadow = new Shadow { Brush = new SolidColorBrush(Color.FromArgb("#4f46e5")), Offset = new Point(0, 4), Radius = 10, Opacity = 0.4f },
            Content = new VerticalStackLayout
            {
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                Spacing = 4,
                Children =
                {
                    new Image { Source = "attachment.png", WidthRequest = 22, HeightRequest = 22, HorizontalOptions = LayoutOptions.Center },
                    new Label { Text = "Pick File", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Colors.White, HorizontalOptions = LayoutOptions.Center }
                }
            }
        };
        pickButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await PickFileForField(field, statusLabel))
        });
        container.Children.Add(pickButton);

        // Loading indicator
        var loadingStack = new VerticalStackLayout { Spacing = 8, HorizontalOptions = LayoutOptions.Center, IsVisible = false };
        loadingStack.Children.Add(new ActivityIndicator { IsRunning = true, Color = Color.FromArgb("#818cf8"), HeightRequest = 30, WidthRequest = 30 });
        loadingStack.Children.Add(new Label { Text = "Uploading file...", FontSize = 12, TextColor = Color.FromArgb("#94a3b8"), HorizontalOptions = LayoutOptions.Center });
        container.Children.Add(loadingStack);

        // Remove button
        var removeButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 22 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#4a1f1f"),
            Padding = Thickness.Zero,
            HeightRequest = 48,
            IsVisible = !string.IsNullOrEmpty(existingValue),
            Background = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1),
                GradientStops = new GradientStopCollection
                {
                    new GradientStop { Color = Color.FromArgb("#2d1515"), Offset = 0.0f },
                    new GradientStop { Color = Color.FromArgb("#1a0d0d"), Offset = 1.0f }
                }
            },
            Content = new Label { Text = "Remove File", FontSize = 14, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#f87171"), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center }
        };
        removeButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await RemoveUploadForField(field, null, null, statusLabel, removeButton, "No file selected"))
        });
        container.Children.Add(removeButton);

        _fieldControls[field.Id] = container;
        return container;
    }

    private async Task ResolveAndSetImageAsync(Image image, string url)
    {
        var resolvedSource = await ImageUrlResolver.ResolveImageSourceAsync(url, _blobStorageService);
        image.Source = resolvedSource;
    }

    private async Task PickImageForField(TemplateField field, Image previewImage, Border previewBorder, Label statusLabel)
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync();
            if (result == null) return;
            await UploadImageForField(field, result, previewImage, previewBorder, statusLabel);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Error picking image: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"Unable to pick image: {ex.Message}", "OK");
        }
    }

    private async Task CaptureImageForField(TemplateField field, Image previewImage, Border previewBorder, Label statusLabel)
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await this.ShowStyledAlertAsync("Not Supported", "Camera is not supported on this device.", "OK");
                return;
            }
            var result = await MediaPicker.Default.CapturePhotoAsync();
            if (result == null) return;
            await UploadImageForField(field, result, previewImage, previewBorder, statusLabel);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Error capturing image: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"Unable to capture image: {ex.Message}", "OK");
        }
    }

    private async Task UploadImageForField(TemplateField field, FileResult photo, Image previewImage, Border previewBorder, Label statusLabel)
    {
        try
        {
            statusLabel.Text = "Uploading image...";

            // Delete previous non-original upload for this field
            if (_uploadedUrls.TryGetValue(field.Id, out var oldUrl) &&
                (!_originalUrls.TryGetValue(field.Id, out var origUrl) || oldUrl != origUrl))
            {
                try { await _blobStorageService.DeleteFileAsync(oldUrl); } catch { }
            }

            using var stream = await photo.OpenReadAsync();
            var url = await _blobStorageService.UploadImageAsync(stream, photo.FileName);

            if (!string.IsNullOrEmpty(url))
            {
                _uploadedUrls[field.Id] = url;
                var resolvedSource = await ImageUrlResolver.ResolveImageSourceAsync(url, _blobStorageService);
                previewImage.Source = resolvedSource;
                previewBorder.IsVisible = true;
                statusLabel.Text = photo.FileName;
                ShowRemoveButton(field);
            }
            else
            {
                statusLabel.Text = "Upload failed. Try again.";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Error uploading image: {ex.Message}");
            statusLabel.Text = "Upload failed. Try again.";
            await this.ShowStyledAlertAsync("Upload Error", $"Failed to upload image: {ex.Message}", "OK");
        }
    }

    private async Task PickFileForField(TemplateField field, Label statusLabel)
    {
        try
        {
            var customFileType = new FilePickerFileType(new Dictionary<DevicePlatform, IEnumerable<string>>
            {
                { DevicePlatform.iOS, new[] { "public.pdf", "com.adobe.pdf", "public.composite-content", "com.microsoft.word.doc", "org.openxmlformats.wordprocessingml.document" } },
                { DevicePlatform.Android, new[] { "application/pdf", "application/msword", "application/vnd.openxmlformats-officedocument.wordprocessingml.document" } },
                { DevicePlatform.WinUI, new[] { ".pdf", ".doc", ".docx" } },
                { DevicePlatform.MacCatalyst, new[] { "pdf", "doc", "docx" } }
            });

            var result = await FilePicker.Default.PickAsync(new PickOptions
            {
                PickerTitle = "Select a document",
                FileTypes = customFileType
            });

            if (result == null) return;

            statusLabel.Text = $"Uploading {result.FileName}...";

            // Delete previous non-original upload for this field
            if (_uploadedUrls.TryGetValue(field.Id, out var oldUrl) &&
                (!_originalUrls.TryGetValue(field.Id, out var origUrl) || oldUrl != origUrl))
            {
                try { await _blobStorageService.DeleteFileAsync(oldUrl); } catch { }
            }

            using var stream = await result.OpenReadAsync();
            var url = await _blobStorageService.UploadDocumentAsync(stream, result.FileName);

            if (!string.IsNullOrEmpty(url))
            {
                _uploadedUrls[field.Id] = url;
                statusLabel.Text = result.FileName;
                ShowRemoveButton(field);
            }
            else
            {
                statusLabel.Text = "Upload failed. Try again.";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Error picking file: {ex.Message}");
            statusLabel.Text = "Upload failed. Try again.";
            await this.ShowStyledAlertAsync("Upload Error", $"Failed to upload file: {ex.Message}", "OK");
        }
    }

    private async Task RemoveUploadForField(TemplateField field, Image? previewImage, Border? previewBorder, Label statusLabel, Border removeButton, string defaultText)
    {
        try
        {
            if (_uploadedUrls.TryGetValue(field.Id, out var url))
            {
                // Only delete from blob if it's not the original (original is deleted on save)
                if (!_originalUrls.TryGetValue(field.Id, out var origUrl) || url != origUrl)
                {
                    await _blobStorageService.DeleteFileAsync(url);
                }
                _uploadedUrls.Remove(field.Id);
            }

            if (previewImage != null)
            {
                previewImage.Source = null;
            }
            if (previewBorder != null)
            {
                previewBorder.IsVisible = false;
            }

            statusLabel.Text = defaultText;
            removeButton.IsVisible = false;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Error removing upload: {ex.Message}");
        }
    }

    private void ShowRemoveButton(TemplateField field)
    {
        if (_fieldControls.TryGetValue(field.Id, out var container) && container is StackLayout stack)
        {
            // The remove button is a Border placed directly in the container whose
            // Label content starts with "Remove" (e.g. "Remove Image" / "Remove File").
            foreach (var child in stack.Children)
            {
                if (child is Border border && border.Content is Label lbl &&
                    lbl.Text.StartsWith("Remove", StringComparison.Ordinal))
                {
                    border.IsVisible = true;
                }
            }
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (_isSaving) return;

        if (string.IsNullOrWhiteSpace(TitleEntry.Text))
        {
            var loc = LocalizationService.Instance;
            await this.ShowStyledAlertAsync(loc["Form_ValidationTitle"], loc["Form_ValidationTemplateDocTitleRequired"], loc["Alert_OK"]);
            return;
        }

        try
        {
            _isSaving = true;

            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await this.ShowStyledAlertAsync("Error", "You must be logged in.", "OK");
                _isSaving = false;
                return;
            }

            var updated = new TemplatedDocument
            {
                Id = _existingDocument.Id,
                Title = TitleEntry.Text,
                TemplateName = _existingDocument.TemplateName,
                TemplateId = _existingDocument.TemplateId,
                FieldValues = CollectFieldValues(),
                OwnerId = userId.Value,
                CreatedAt = _existingDocument.CreatedAt
            };

            var success = await _onUpdate(updated);
            if (success)
            {
                await Navigation.PopAsync();
            }
            else
            {
                await this.ShowStyledAlertAsync("Error", "Failed to save changes. Please try again.", "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Error: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"An error occurred: {ex.Message}", "OK");
        }
        finally
        {
            _isSaving = false;
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        try
        {
            if (Navigation.NavigationStack.Count > 1)
                await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Navigation error: {ex.Message}");
        }
    }
}
