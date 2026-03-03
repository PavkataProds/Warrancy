using Microsoft.Maui.Controls.Shapes;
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
                FontSize = 13,
                TextColor = Color.FromArgb("#cbd5e1")
            });

            // Get existing value
            string? existingValue = null;
            if (_existingDocument.FieldValues?.TryGetValue(field.Id.ToString(), out var val) == true)
            {
                existingValue = val?.ToString();
            }

            var inputBorder = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                StrokeThickness = 1,
                Stroke = Color.FromArgb("#4c5d7a"),
                Padding = new Thickness(12, 8),
                BackgroundColor = Color.FromArgb("#1a2332")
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
                FontSize = 13,
                TextColor = Color.FromArgb("#cbd5e1")
            });

            var inputBorder = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                StrokeThickness = 1,
                Stroke = Color.FromArgb("#4c5d7a"),
                Padding = new Thickness(12, 8),
                BackgroundColor = Color.FromArgb("#1a2332")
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
        var container = new StackLayout { Spacing = 8 };

        var previewImage = new Image
        {
            HeightRequest = 150,
            Aspect = Aspect.AspectFit,
            IsVisible = false
        };
        container.Children.Add(previewImage);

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
            previewImage.Source = ImageSource.FromUri(new Uri(existingValue));
            previewImage.IsVisible = true;
            statusLabel.Text = "Current image";
        }

        var buttonsRow = new StackLayout { Orientation = StackOrientation.Horizontal, Spacing = 8, HorizontalOptions = LayoutOptions.Center };

        var pickButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#10b981"),
            Padding = new Thickness(14, 8),
            BackgroundColor = Color.FromArgb("#1510b981"),
            Content = new Label { Text = "Pick Image", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#10b981"), HorizontalOptions = LayoutOptions.Center }
        };
        pickButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await PickImageForField(field, previewImage, statusLabel))
        });
        buttonsRow.Children.Add(pickButton);

        var cameraButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#10b981"),
            Padding = new Thickness(14, 8),
            BackgroundColor = Color.FromArgb("#1510b981"),
            Content = new Label { Text = "Camera", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#10b981"), HorizontalOptions = LayoutOptions.Center }
        };
        cameraButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await CaptureImageForField(field, previewImage, statusLabel))
        });
        buttonsRow.Children.Add(cameraButton);

        var removeButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#ef4444"),
            Padding = new Thickness(14, 8),
            BackgroundColor = Color.FromArgb("#15ef4444"),
            IsVisible = !string.IsNullOrEmpty(existingValue),
            Content = new Label { Text = "Remove", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#ef4444"), HorizontalOptions = LayoutOptions.Center }
        };
        removeButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await RemoveUploadForField(field, previewImage, statusLabel, removeButton, "No image selected"))
        });
        buttonsRow.Children.Add(removeButton);

        container.Children.Add(buttonsRow);

        _fieldControls[field.Id] = container;
        return container;
    }

    private StackLayout CreateFileUpload(TemplateField field, string? existingValue)
    {
        var container = new StackLayout { Spacing = 8 };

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

        var buttonsRow = new StackLayout { Orientation = StackOrientation.Horizontal, Spacing = 8, HorizontalOptions = LayoutOptions.Center };

        var pickButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#10b981"),
            Padding = new Thickness(14, 8),
            BackgroundColor = Color.FromArgb("#1510b981"),
            Content = new Label { Text = "Pick File", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#10b981"), HorizontalOptions = LayoutOptions.Center }
        };
        pickButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await PickFileForField(field, statusLabel))
        });
        buttonsRow.Children.Add(pickButton);

        var removeButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#ef4444"),
            Padding = new Thickness(14, 8),
            BackgroundColor = Color.FromArgb("#15ef4444"),
            IsVisible = !string.IsNullOrEmpty(existingValue),
            Content = new Label { Text = "Remove", FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#ef4444"), HorizontalOptions = LayoutOptions.Center }
        };
        removeButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await RemoveUploadForField(field, null, statusLabel, removeButton, "No file selected"))
        });
        buttonsRow.Children.Add(removeButton);

        container.Children.Add(buttonsRow);

        _fieldControls[field.Id] = container;
        return container;
    }

    private async Task PickImageForField(TemplateField field, Image previewImage, Label statusLabel)
    {
        try
        {
            var result = await MediaPicker.Default.PickPhotoAsync();
            if (result == null) return;
            await UploadImageForField(field, result, previewImage, statusLabel);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Error picking image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to pick image: {ex.Message}", "OK");
        }
    }

    private async Task CaptureImageForField(TemplateField field, Image previewImage, Label statusLabel)
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await DisplayAlert("Not Supported", "Camera is not supported on this device.", "OK");
                return;
            }
            var result = await MediaPicker.Default.CapturePhotoAsync();
            if (result == null) return;
            await UploadImageForField(field, result, previewImage, statusLabel);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Error capturing image: {ex.Message}");
            await DisplayAlert("Error", $"Unable to capture image: {ex.Message}", "OK");
        }
    }

    private async Task UploadImageForField(TemplateField field, FileResult photo, Image previewImage, Label statusLabel)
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
                previewImage.Source = ImageSource.FromUri(new Uri(url));
                previewImage.IsVisible = true;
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
            await DisplayAlert("Upload Error", $"Failed to upload image: {ex.Message}", "OK");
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
            await DisplayAlert("Upload Error", $"Failed to upload file: {ex.Message}", "OK");
        }
    }

    private async Task RemoveUploadForField(TemplateField field, Image? previewImage, Label statusLabel, Border removeButton, string defaultText)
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
                previewImage.IsVisible = false;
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
            foreach (var child in stack.Children)
            {
                if (child is StackLayout row)
                {
                    foreach (var btn in row.Children)
                    {
                        if (btn is Border border && border.Content is Label lbl && lbl.Text == "Remove")
                            border.IsVisible = true;
                    }
                }
            }
        }
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (_isSaving) return;

        if (string.IsNullOrWhiteSpace(TitleEntry.Text))
        {
            await DisplayAlert("Validation", "Please enter a document title.", "OK");
            return;
        }

        try
        {
            _isSaving = true;

            var userId = await _authService.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in.", "OK");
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
                await DisplayAlert("Error", "Failed to save changes. Please try again.", "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[EditTemplatedDocumentPage] Error: {ex.Message}");
            await DisplayAlert("Error", $"An error occurred: {ex.Message}", "OK");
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
