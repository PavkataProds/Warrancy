using System.Diagnostics;
using System.Linq;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Add;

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

            LoadingLabel.Text = "Scanning document...";

            using var fileStream = File.OpenRead(_imageFilePath);
            _scanResult = await _scanClient.ScanDocumentAsync(fileStream, _fileName, _mimeType);

            if (string.IsNullOrWhiteSpace(_scanResult.FullText))
            {
                LoadingSection.IsVisible = false;
                ErrorSection.IsVisible = true;
                ErrorLabel.Text = "No text could be extracted from this document. Try a clearer image.";
                return;
            }

            Debug.WriteLine($"[ScanResultPage] Classified as {_scanResult.DocumentType} (confidence: {_scanResult.ClassificationConfidence:P0})");

            const double autoAcceptThreshold = 0.85;
            const double suggestThreshold = 0.45;

            // High confidence — auto-proceed without asking
            if (_scanResult.DocumentType != "Unknown" && _scanResult.ClassificationConfidence >= autoAcceptThreshold)
            {
                LoadingLabel.Text = $"Detected {_scanResult.DocumentType} — opening form...";
                await NavigateToAddPage(_scanResult.DocumentType, _scanResult.Fields);
                return;
            }

            // Medium confidence or a low-confidence guess — ask the user to confirm the type
            if (_scanResult.ClassificationConfidence >= suggestThreshold || _scanResult.DocumentType != "Unknown")
            {
                LoadingSection.IsVisible = false;
                var confirmedType = await PromptUserForDocumentTypeAsync(_scanResult.DocumentType, _scanResult.ClassificationConfidence);
                if (confirmedType == null)
                {
                    // User dismissed — drop back to the scan result fallback UI
                }
                else if (confirmedType != "file")
                {
                    await NavigateToAddPage(confirmedType, _scanResult.Fields);
                    return;
                }
                // "file" falls through to the raw-text fallback UI below
            }

            // Fallback review UI (very low confidence / Unknown, or user chose "Save as File")
            HeaderTitle.Text = "Scanned Text";
            HeaderSubtitle.Text = "We couldn't determine the document type. You can save it as a file.";

            if (_scanResult.DocumentType != "Unknown")
            {
                DetectedTypeSection.IsVisible = true;
                DetectedTypeLabel.Text = $"Possible type: {_scanResult.DocumentType}";
                DetectedConfidenceLabel.Text = $"Low confidence ({_scanResult.ClassificationConfidence:P0})";
            }

            ExtractedTextEditor.Text = _scanResult.FullText;

            LoadingSection.IsVisible = false;
            ResultSection.IsVisible = true;
            ContinueButton.IsEnabled = true;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[ScanResultPage] Error: {ex.Message}");
            LoadingSection.IsVisible = false;
            ErrorSection.IsVisible = true;
            var message = string.IsNullOrWhiteSpace(ex.Message)
                ? "The scan service is currently unavailable. Please try again shortly."
                : ex.Message;

            ErrorLabel.Text = message;
        }
    }

    /// <summary>
    /// Shows an action sheet asking the user to confirm or override the AI's document-type suggestion.
    /// Returns the chosen type string ("Warranty", "Certificate", "Contract", "Invoice"),
    /// "file" when the user wants to save as a raw file, or null when cancelled.
    /// </summary>
    private async Task<string?> PromptUserForDocumentTypeAsync(string aiSuggestedType, double confidence)
    {
        var confidenceText = aiSuggestedType == "Unknown"
            ? "The AI couldn't determine the document type."
            : $"AI detected: {aiSuggestedType} ({confidence:P0} confident)";

        var message = $"{confidenceText}\n\nWhat type of document did you scan?";

        // List all types; put the AI suggestion first for convenience
        var allTypes = new[] { "Warranty", "Certificate", "Contract", "Invoice" };
        var orderedTypes = aiSuggestedType != "Unknown"
            ? allTypes.OrderBy(t => t == aiSuggestedType ? 0 : 1).ToArray()
            : allTypes;

        var buttons = orderedTypes
            .Select(t => t == aiSuggestedType && aiSuggestedType != "Unknown" ? $"{t} (AI suggestion)" : t)
            .Append("Save as File")
            .ToArray();

        var result = await DisplayActionSheet(message, "Cancel", null, buttons);

        if (result == null || result == "Cancel")
            return null;

        if (result == "Save as File")
            return "file";

        // Strip the "(AI suggestion)" suffix if present
        return result.Replace(" (AI suggestion)", string.Empty);
    }

    private async Task NavigateToAddPage(string documentType, Dictionary<string, string> fields)
    {
        // Remove this page from navigation and push the Add page instead
        Page addPage = documentType switch
        {
            "Warranty" => CreateWarrantyPage(fields),
            "Certificate" => CreateCertificatePage(fields),
            "Contract" => CreateContractPage(fields),
            "Invoice" => CreateInvoicePage(fields),
            _ => null!
        };

        if (addPage == null)
        {
            // Fallback: show review UI
            HeaderTitle.Text = "Scanned Text";
            HeaderSubtitle.Text = "Review the text extracted from your document.";
            ExtractedTextEditor.Text = _scanResult?.FullText ?? string.Empty;
            LoadingSection.IsVisible = false;
            ResultSection.IsVisible = true;
            ContinueButton.IsEnabled = true;
            return;
        }

        // Replace this page with the Add page in the navigation stack
        var nav = Navigation;
        nav.InsertPageBefore(addPage, this);
        await nav.PopAsync(false);
    }

    private AddWarrantyPage CreateWarrantyPage(Dictionary<string, string> fields)
    {
        var page = new AddWarrantyPage(async warranty =>
        {
            try
            {
                var success = await WarrantyRepository.AddWarrantyAsync(warranty);
                if (success)
                {
                    await _onDocumentAdded();
                    await Navigation.PopToRootAsync();
                }
                return success;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ScanResultPage] Error adding warranty: {ex.Message}");
                return false;
            }
        });
        page.PopulateFromScanData(fields, _imageFilePath);
        return page;
    }

    private AddCertificatePage CreateCertificatePage(Dictionary<string, string> fields)
    {
        var page = new AddCertificatePage(async certificate =>
        {
            try
            {
                var success = await CertificateRepository.AddCertificateAsync(certificate);
                if (success)
                {
                    await _onDocumentAdded();
                    await Navigation.PopToRootAsync();
                }
                return success;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ScanResultPage] Error adding certificate: {ex.Message}");
                return false;
            }
        });
        page.PopulateFromScanData(fields, _imageFilePath);
        return page;
    }

    private AddContractPage CreateContractPage(Dictionary<string, string> fields)
    {
        var page = new AddContractPage(async contract =>
        {
            try
            {
                var success = await ContractRepository.AddContractAsync(contract);
                if (success)
                {
                    await _onDocumentAdded();
                    await Navigation.PopToRootAsync();
                }
                return success;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ScanResultPage] Error adding contract: {ex.Message}");
                return false;
            }
        });
        page.PopulateFromScanData(fields, _imageFilePath);
        return page;
    }

    private AddInvoicePage CreateInvoicePage(Dictionary<string, string> fields)
    {
        var page = new AddInvoicePage(async invoice =>
        {
            try
            {
                var success = await InvoiceRepository.AddInvoiceAsync(invoice);
                if (success)
                {
                    await _onDocumentAdded();
                    await Navigation.PopToRootAsync();
                }
                return success;
            }
            catch (Exception ex)
            {
                Debug.WriteLine($"[ScanResultPage] Error adding invoice: {ex.Message}");
                return false;
            }
        });
        page.PopulateFromScanData(fields, _imageFilePath);
        return page;
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnContinueClicked(object sender, EventArgs e)
    {
        try
        {
            // Save as SimpleFileDocument with the scanned text and the original image
            var blobService = new BlobStorageService();

            using var uploadStream = File.OpenRead(_imageFilePath);
            var imageUrl = await blobService.UploadImageAsync(uploadStream, _fileName);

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
