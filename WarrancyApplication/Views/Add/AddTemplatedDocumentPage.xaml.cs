using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Add;

public partial class AddTemplatedDocumentPage : ContentPage
{
    private readonly Func<TemplatedDocument, Task<bool>> _onAdd;
    private readonly AuthenticationService _authService;
    private readonly BlobStorageService _blobStorageService;
    private readonly DocumentTemplate _template;
    private readonly Dictionary<Guid, View> _fieldControls = new();
    private readonly Dictionary<Guid, string> _uploadedUrls = new();
    private readonly LocalizationService _loc = LocalizationService.Instance;
    private bool _isSaving;

    public AddTemplatedDocumentPage(DocumentTemplate template, Func<TemplatedDocument, Task<bool>> onAddCallback)
    {
        InitializeComponent();
        _template = template ?? throw new ArgumentNullException(nameof(template));
        _onAdd = onAddCallback ?? throw new ArgumentNullException(nameof(onAddCallback));
        _authService = AuthenticationService.Instance;
        _blobStorageService = new BlobStorageService();

        PageTitleLabel.Text = _loc.Get("Form_NewTemplateDoc", _template.Name);
        TemplateNameLabel.Text = _loc.Get("Form_TemplateSubtitle", _template.Name);
        _loc.LanguageChanged += ApplyLocalizationTemplatedDoc;
        ApplyLocalizationTemplatedDoc();

        GenerateFormFields();
    }

    private void ApplyLocalizationTemplatedDoc()
    {
        PageTitleLabel.Text = _loc.Get("Form_NewTemplateDoc", _template.Name);
        TemplateNameLabel.Text = _loc.Get("Form_TemplateSubtitle", _template.Name);
        DocTitleFieldLabel.Text = _loc["Form_DocTitleField"];
        TemplateFieldsSectionLabel.Text = _loc["Form_TemplateFieldsSection"];
        SaveDocLabel.Text = _loc["Form_SaveDocument"];
        TitleEntry.Placeholder = _loc["Form_Placeholder_TemplateDoc"];
    }

    private void GenerateFormFields()
    {
        FormContainer.Children.Clear();
        _fieldControls.Clear();

        foreach (var field in _template.Fields.OrderBy(f => f.Order))
        {
            var fieldContainer = new StackLayout { Spacing = 6 };

            var labelText = field.FieldLabel + (field.IsRequired ? " *" : "");
            fieldContainer.Children.Add(new Label
            {
                Text = labelText,
                FontSize = 13,
                TextColor = Color.FromArgb("#c9a84c")
            });

            var inputBorder = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 12 },
                StrokeThickness = 1,
                Stroke = Color.FromArgb("#40c9a84c"),
                Padding = new Thickness(12, 8),
                BackgroundColor = Color.FromArgb("#15100a20")
            };

            View control = field.Type switch
            {
                FieldType.Text or FieldType.Email or FieldType.Phone or FieldType.Url => CreateEntry(field),
                FieldType.TextArea => CreateEditor(field),
                FieldType.Number or FieldType.Currency => CreateNumericEntry(field),
                FieldType.Date => CreateDatePicker(field),
                FieldType.Boolean => CreateSwitch(field),
                FieldType.Dropdown => CreatePicker(field),
                FieldType.Image => CreateImageUpload(field),
                FieldType.File => CreateFileUpload(field),
                _ => CreateEntry(field)
            };

            if (control is Switch)
            {
                fieldContainer.Children.Add(control);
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

        if (!_template.Fields.Any())
        {
            FormContainer.Children.Add(new Label
            {
                Text = "This template has no fields defined.",
                FontSize = 14,
                TextColor = Color.FromArgb("#8a7d5a"),
                HorizontalOptions = LayoutOptions.Center,
                Margin = new Thickness(0, 20)
            });
        }
    }

    private Entry CreateEntry(TemplateField field)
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
            PlaceholderColor = Color.FromArgb("#8a7d5a"),
            TextColor = Color.FromArgb("#e8d5a0"),
            FontSize = 14,
            Keyboard = keyboard,
            Text = field.DefaultValue ?? ""
        };
    }

    private Editor CreateEditor(TemplateField field)
    {
        return new Editor
        {
            Placeholder = field.Options?.Placeholder ?? field.FieldLabel,
            BackgroundColor = Colors.Transparent,
            PlaceholderColor = Color.FromArgb("#8a7d5a"),
            TextColor = Color.FromArgb("#e8d5a0"),
            FontSize = 14,
            HeightRequest = 80,
            AutoSize = EditorAutoSizeOption.TextChanges,
            Text = field.DefaultValue ?? ""
        };
    }

    private Entry CreateNumericEntry(TemplateField field)
    {
        return new Entry
        {
            Placeholder = field.Options?.Placeholder ?? field.FieldLabel,
            BackgroundColor = Colors.Transparent,
            PlaceholderColor = Color.FromArgb("#8a7d5a"),
            TextColor = Color.FromArgb("#e8d5a0"),
            FontSize = 14,
            Keyboard = Keyboard.Numeric,
            Text = field.DefaultValue ?? ""
        };
    }

    private DatePicker CreateDatePicker(TemplateField field)
    {
        return new DatePicker
        {
            TextColor = Color.FromArgb("#e8d5a0"),
            BackgroundColor = Colors.Transparent,
            FontSize = 14,
            Date = DateTime.TryParse(field.DefaultValue, out var d) ? d : DateTime.Today
        };
    }

    private StackLayout CreateSwitch(TemplateField field)
    {
        var row = new StackLayout
        {
            Orientation = StackOrientation.Horizontal,
            Spacing = 10
        };
        var sw = new Switch
        {
            OnColor = Color.FromArgb("#c9a84c"),
            ThumbColor = Color.FromArgb("#e8d5a0"),
            IsToggled = bool.TryParse(field.DefaultValue, out var b) && b
        };
        row.Children.Add(sw);
        row.Children.Add(new Label
        {
            Text = field.FieldLabel,
            FontSize = 14,
            TextColor = Color.FromArgb("#e8d5a0"),
            VerticalOptions = LayoutOptions.Center
        });

        // Store the Switch itself as the control for value retrieval
        _fieldControls[field.Id] = sw;
        return row;
    }

    private Picker CreatePicker(TemplateField field)
    {
        var picker = new Picker
        {
            TextColor = Color.FromArgb("#e8d5a0"),
            FontSize = 14,
            Title = field.Options?.Placeholder ?? _loc["TDoc_SelectOption"]
        };

        if (field.Options?.DropdownValues != null)
        {
            foreach (var val in field.Options.DropdownValues)
            {
                picker.Items.Add(val);
            }
        }

        if (!string.IsNullOrEmpty(field.DefaultValue))
        {
            var idx = picker.Items.IndexOf(field.DefaultValue);
            if (idx >= 0) picker.SelectedIndex = idx;
        }

        return picker;
    }

    private Dictionary<string, object> CollectFieldValues()
    {
        var values = new Dictionary<string, object>();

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
            {
                values[field.Id.ToString()] = value;
            }
        }

        return values;
    }

    private bool ValidateFields()
    {
        foreach (var field in _template.Fields.Where(f => f.IsRequired))
        {
            if (!_fieldControls.TryGetValue(field.Id, out var control))
                return false;

            bool hasValue = control switch
            {
                Entry entry => !string.IsNullOrWhiteSpace(entry.Text),
                Editor editor => !string.IsNullOrWhiteSpace(editor.Text),
                Picker picker => picker.SelectedIndex >= 0,
                Switch => true,
                DatePicker => true,
                _ => _uploadedUrls.ContainsKey(field.Id)
            };

            if (!hasValue) return false;
        }

        return true;
    }

    private async void OnSaveClicked(object sender, EventArgs e)
    {
        if (_isSaving) return;

        if (string.IsNullOrWhiteSpace(TitleEntry.Text))
        {
            await this.ShowStyledAlertAsync(_loc["Form_ValidationTitle"], _loc["Form_ValidationTemplateDocTitleRequired"], _loc["Alert_OK"]);
            return;
        }

        if (!ValidateFields())
        {
            await this.ShowStyledAlertAsync(_loc["Form_ValidationTitle"], _loc["Form_ValidationTemplateRequiredFields"], _loc["Alert_OK"]);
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

            var document = new TemplatedDocument
            {
                Id = Guid.Empty,
                Title = TitleEntry.Text,
                TemplateName = _template.Name,
                TemplateId = _template.Id,
                FieldValues = CollectFieldValues(),
                OwnerId = userId.Value
            };

            var success = await _onAdd(document);
            if (success)
            {
                await Navigation.PopAsync();
            }
            else
            {
                await this.ShowStyledAlertAsync("Error", "Failed to save document. Please try again.", "OK");
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddTemplatedDocumentPage] Error: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"An error occurred: {ex.Message}", "OK");
        }
        finally
        {
            _isSaving = false;
        }
    }

    private StackLayout CreateImageUpload(TemplateField field)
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
            Text = _loc["TDoc_NoImage"],
            FontSize = 12,
            TextColor = Color.FromArgb("#8a7d5a"),
            HorizontalOptions = LayoutOptions.Center
        };
        container.Children.Add(statusLabel);

        var buttonsRow = new StackLayout { Orientation = StackOrientation.Horizontal, Spacing = 8, HorizontalOptions = LayoutOptions.Center };

        var pickButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#c9a84c"),
            Padding = new Thickness(14, 8),
            BackgroundColor = Color.FromArgb("#18c9a84c"),
            Content = new Label { Text = _loc["TDoc_PickImage"], FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#c9a84c"), HorizontalOptions = LayoutOptions.Center }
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
            Stroke = Color.FromArgb("#c9a84c"),
            Padding = new Thickness(14, 8),
            BackgroundColor = Color.FromArgb("#18c9a84c"),
            Content = new Label { Text = _loc["TDoc_Camera"], FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#c9a84c"), HorizontalOptions = LayoutOptions.Center }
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
            Stroke = Color.FromArgb("#c97070"),
            Padding = new Thickness(14, 8),
            BackgroundColor = Color.FromArgb("#18c97070"),
            IsVisible = false,
            Content = new Label { Text = _loc["TDoc_Remove"], FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#c97070"), HorizontalOptions = LayoutOptions.Center }
        };
        removeButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await RemoveUploadForField(field, previewImage, statusLabel, removeButton, _loc["TDoc_NoImage"]))
        });
        buttonsRow.Children.Add(removeButton);

        container.Children.Add(buttonsRow);

        _fieldControls[field.Id] = container;
        return container;
    }

    private StackLayout CreateFileUpload(TemplateField field)
    {
        var container = new StackLayout { Spacing = 8 };

        var statusLabel = new Label
        {
            Text = _loc["TDoc_NoFile"],
            FontSize = 12,
            TextColor = Color.FromArgb("#8a7d5a"),
            HorizontalOptions = LayoutOptions.Center
        };
        container.Children.Add(statusLabel);

        var buttonsRow = new StackLayout { Orientation = StackOrientation.Horizontal, Spacing = 8, HorizontalOptions = LayoutOptions.Center };

        var pickButton = new Border
        {
            StrokeShape = new RoundRectangle { CornerRadius = 10 },
            StrokeThickness = 1,
            Stroke = Color.FromArgb("#c9a84c"),
            Padding = new Thickness(14, 8),
            BackgroundColor = Color.FromArgb("#18c9a84c"),
            Content = new Label { Text = _loc["TDoc_PickFile"], FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#c9a84c"), HorizontalOptions = LayoutOptions.Center }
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
            Stroke = Color.FromArgb("#c97070"),
            Padding = new Thickness(14, 8),
            BackgroundColor = Color.FromArgb("#18c97070"),
            IsVisible = false,
            Content = new Label { Text = _loc["TDoc_Remove"], FontSize = 13, FontAttributes = FontAttributes.Bold, TextColor = Color.FromArgb("#c97070"), HorizontalOptions = LayoutOptions.Center }
        };
        removeButton.GestureRecognizers.Add(new TapGestureRecognizer
        {
            Command = new Command(async () => await RemoveUploadForField(field, null, statusLabel, removeButton, _loc["TDoc_NoFile"]))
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
            System.Diagnostics.Debug.WriteLine($"[AddTemplatedDocumentPage] Error picking image: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"Unable to pick image: {ex.Message}", "OK");
        }
    }

    private async Task CaptureImageForField(TemplateField field, Image previewImage, Label statusLabel)
    {
        try
        {
            if (!MediaPicker.Default.IsCaptureSupported)
            {
                await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc["TDoc_CameraNotSupported"], "OK");
                return;
            }
            var result = await MediaPicker.Default.CapturePhotoAsync();
            if (result == null) return;
            await UploadImageForField(field, result, previewImage, statusLabel);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddTemplatedDocumentPage] Error capturing image: {ex.Message}");
            await this.ShowStyledAlertAsync("Error", $"Unable to capture image: {ex.Message}", "OK");
        }
    }

    private async Task UploadImageForField(TemplateField field, FileResult photo, Image previewImage, Label statusLabel)
    {
        try
        {
            statusLabel.Text = _loc["TDoc_Uploading"];

            // Delete previous upload for this field if any
            if (_uploadedUrls.TryGetValue(field.Id, out var oldUrl))
            {
                try { await _blobStorageService.DeleteFileAsync(oldUrl); } catch { }
                _uploadedUrls.Remove(field.Id);
            }

            using var stream = await photo.OpenReadAsync();
            var url = await _blobStorageService.UploadImageAsync(stream, photo.FileName);

            if (!string.IsNullOrEmpty(url))
            {
                _uploadedUrls[field.Id] = url;
                var resolvedSource = await ImageUrlResolver.ResolveImageSourceAsync(url, _blobStorageService);
                previewImage.Source = resolvedSource;
                previewImage.IsVisible = true;
                statusLabel.Text = photo.FileName;

                // Show remove button
                if (_fieldControls.TryGetValue(field.Id, out var container) && container is StackLayout stack)
                {
                    foreach (var child in stack.Children)
                    {
                        if (child is StackLayout row)
                        {
                            foreach (var btn in row.Children)
                            {
                                if (btn is Border border && border.Content is Label lbl && lbl.Text == _loc["TDoc_Remove"])
                                    border.IsVisible = true;
                            }
                        }
                    }
                }
            }
            else
            {
                statusLabel.Text = _loc["TDoc_UploadFailed"];
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddTemplatedDocumentPage] Error uploading image: {ex.Message}");
            statusLabel.Text = _loc["TDoc_UploadFailed"];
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

            statusLabel.Text = _loc["TDoc_Uploading"];

            // Delete previous upload for this field if any
            if (_uploadedUrls.TryGetValue(field.Id, out var oldUrl))
            {
                try { await _blobStorageService.DeleteFileAsync(oldUrl); } catch { }
                _uploadedUrls.Remove(field.Id);
            }

            using var stream = await result.OpenReadAsync();
            var url = await _blobStorageService.UploadDocumentAsync(stream, result.FileName);

            if (!string.IsNullOrEmpty(url))
            {
                _uploadedUrls[field.Id] = url;
                statusLabel.Text = result.FileName;

                // Show remove button
                if (_fieldControls.TryGetValue(field.Id, out var container) && container is StackLayout stack)
                {
                    foreach (var child in stack.Children)
                    {
                        if (child is StackLayout row)
                        {
                            foreach (var btn in row.Children)
                            {
                                if (btn is Border border && border.Content is Label lbl && lbl.Text == _loc["TDoc_Remove"])
                                    border.IsVisible = true;
                            }
                        }
                    }
                }
            }
            else
            {
                statusLabel.Text = _loc["TDoc_UploadFailed"];
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddTemplatedDocumentPage] Error picking file: {ex.Message}");
            statusLabel.Text = _loc["TDoc_UploadFailed"];
            await this.ShowStyledAlertAsync("Upload Error", $"Failed to upload file: {ex.Message}", "OK");
        }
    }

    private async Task RemoveUploadForField(TemplateField field, Image? previewImage, Label statusLabel, Border removeButton, string defaultText)
    {
        try
        {
            if (_uploadedUrls.TryGetValue(field.Id, out var url))
            {
                await _blobStorageService.DeleteFileAsync(url);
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
            System.Diagnostics.Debug.WriteLine($"[AddTemplatedDocumentPage] Error removing upload: {ex.Message}");
        }
    }

    private async Task CleanupUploadedFilesAsync()
    {
        foreach (var kvp in _uploadedUrls.ToList())
        {
            try
            {
                await _blobStorageService.DeleteFileAsync(kvp.Value);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AddTemplatedDocumentPage] Failed to cleanup {kvp.Value}: {ex.Message}");
            }
        }
        _uploadedUrls.Clear();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        try
        {
            if (!_isSaving)
                await CleanupUploadedFilesAsync();

            if (Navigation.NavigationStack.Count > 1)
                await Navigation.PopAsync();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddTemplatedDocumentPage] Navigation error: {ex.Message}");
        }
    }
}
