using System.Diagnostics;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Shared;

public partial class ScanResultPage : ContentPage
{
    private readonly string _fileName;
    private readonly string _mimeType;
    private readonly string _imageFilePath;
    private readonly Func<Task> _onDocumentAdded;
    private readonly DocumentScanApiClient _scanClient = new();
    private DocumentScanResponse? _scanResult;

    public ScanResultPage(string fileName, string mimeType, string imageFilePath, Func<Task> onDocumentAdded)
    {
        InitializeComponent();
        _fileName = fileName;
        _mimeType = mimeType;
        _imageFilePath = imageFilePath;
        _onDocumentAdded = onDocumentAdded;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await RunScan();
    }

    private async Task RunScan()
    {
        try
        {
            LoadingSection.IsVisible = true;
            ResultSection.IsVisible = false;
            ErrorSection.IsVisible = false;
            ContinueButton.IsEnabled = false;

            if (!File.Exists(_imageFilePath))
                throw new FileNotFoundException($"Image file not found at path: {_imageFilePath}");

            Debug.WriteLine($"[ScanResultPage] Scanning file: {_imageFilePath} ({_mimeType})");

            using var fileStream = File.OpenRead(_imageFilePath);
            _scanResult = await _scanClient.ScanDocumentAsync(fileStream, _fileName, _mimeType);

            if (!string.IsNullOrWhiteSpace(_scanResult.FullText))
            {
                ExtractedTextEditor.Text = _scanResult.FullText;

                // Show entities if any
                if (_scanResult.Entities.Count > 0)
                {
                    EntitiesSection.IsVisible = true;
                    foreach (var entity in _scanResult.Entities)
                    {
                        var row = new HorizontalStackLayout { Spacing = 8 };
                        row.Children.Add(new Label
                        {
                            Text = $"{entity.Type}:",
                            FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#1A1A2E"),
                            FontSize = 13,
                            VerticalOptions = LayoutOptions.Center
                        });
                        row.Children.Add(new Label
                        {
                            Text = entity.MentionText,
                            TextColor = Color.FromArgb("#333"),
                            FontSize = 13,
                            VerticalOptions = LayoutOptions.Center
                        });
                        row.Children.Add(new Label
                        {
                            Text = $"({entity.Confidence:P0})",
                            TextColor = Color.FromArgb("#999"),
                            FontSize = 11,
                            VerticalOptions = LayoutOptions.Center
                        });
                        EntitiesList.Children.Add(row);
                    }
                }

                LoadingSection.IsVisible = false;
                ResultSection.IsVisible = true;
                ContinueButton.IsEnabled = true;
            }
            else
            {
                LoadingSection.IsVisible = false;
                ErrorSection.IsVisible = true;
                ErrorLabel.Text = "No text could be extracted from this document. Try a clearer image.";
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ScanResultPage] Error: {ex.Message}");
            LoadingSection.IsVisible = false;
            ErrorSection.IsVisible = true;
            ErrorLabel.Text = $"Scan failed: {ex.Message}";
        }
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnContinueClicked(object sender, EventArgs e)
    {
        try
        {
            // Create a SimpleFileDocument with the scanned text and the original image
            var blobService = new BlobStorageService();
            string? imageUrl = null;

            // Upload the scanned image to blob storage
            using var uploadStream = File.OpenRead(_imageFilePath);
            imageUrl = await blobService.UploadImageAsync(uploadStream, _fileName);

            if (string.IsNullOrEmpty(imageUrl))
            {
                await DisplayAlert("Error", "Failed to upload the scanned image.", "OK");
                return;
            }

            var scannedText = ExtractedTextEditor.Text?.Trim() ?? string.Empty;

            var userId = await AuthenticationService.Instance.GetUserIdAsync();
            if (!userId.HasValue)
            {
                await DisplayAlert("Error", "You must be logged in to save documents.", "OK");
                return;
            }

            var doc = new SimpleFileDocument
            {
                Title = $"Scanned - {DateTime.Now:MMM dd yyyy HH:mm}",
                Description = scannedText,
                Category = "Scanned Document",
                FileDate = DateTime.UtcNow,
                OwnerId = userId.Value,
                Elements = new List<Models.Element.DocumentElement>
                {
                    new Models.Element.ImageElement
                    {
                        ImageUrl = imageUrl,
                        Order = 0
                    },
                    new Models.Element.TextElement
                    {
                        Content = scannedText,
                        Order = 1
                    }
                }
            };

            var success = await SimpleFileDocumentRepository.AddSimpleFileDocumentAsync(doc);

            if (success)
            {
                await _onDocumentAdded();
                await DisplayAlert("Success", "Scanned document saved successfully!", "OK");
                await Navigation.PopToRootAsync();
            }
            else
            {
                await DisplayAlert("Error", "Failed to save the scanned document. Please try again.", "OK");
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ScanResultPage] Error saving: {ex.Message}");
            await DisplayAlert("Error", $"Unable to save document: {ex.Message}", "OK");
        }
    }
}
