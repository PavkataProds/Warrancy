using System.Diagnostics;
using System.IO.Compression;
using System.Text;
using System.Text.Json;
using Microsoft.Maui.Controls.Shapes;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Settings;

public partial class StorageDataPage : ContentPage
{
    private readonly SubscriptionApiClient _subscriptionApiClient = new();
    private bool _isPremium;
    private readonly LocalizationService _loc = LocalizationService.Instance;

    // Free-tier limits
    private const int FreeStorageLimitMB = 15;
    private const int FreeDocumentLimit = 5;

    public StorageDataPage()
    {
        InitializeComponent();
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
    }

    private void ApplyLocalization()
    {
        StorageTitleLabel.Text = _loc["Storage_Title"];
        CloudStorageLabel.Text = _loc["Storage_CloudStorage"];
        DocsUploadedLabel.Text = _loc["Storage_DocumentsUploaded"];
        ActionsLabel.Text = _loc["Storage_Actions"];
        ExportDocsLabel.Text = _loc["Storage_ExportDocuments"];
        ExportHintLabel.Text = _loc["Storage_ExportHint"];
        ClearCacheHeaderLabel.Text = _loc["Storage_ClearCache"];
        ExportStatusLabel.Text = _loc["Storage_ExportStatus"];
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await LoadStorageDataAsync();
    }

    private async Task LoadStorageDataAsync()
    {
        try
        {
            var subscription = await _subscriptionApiClient.GetSubscriptionStatusAsync();
            _isPremium = subscription != null &&
                         !string.Equals(subscription.SubscriptionTier, "Free", StringComparison.OrdinalIgnoreCase) &&
                         subscription.IsActive;

            int documentCount = WarrantyRepository.Warranties.Count
                              + ContractRepository.Contracts.Count
                              + InvoiceRepository.Invoices.Count
                              + CertificateRepository.Certificates.Count
                              + SimpleFileDocumentRepository.FileDocuments.Count;

            int storageLimitMB = _isPremium ? 0 : (subscription?.Features?.StorageLimitMB ?? FreeStorageLimitMB);
            if (storageLimitMB <= 0 && !_isPremium)
                storageLimitMB = FreeStorageLimitMB;

            int docLimit = _isPremium ? 0 : (subscription?.Features?.DocumentLimit ?? FreeDocumentLimit);
            if (docLimit <= 0 && !_isPremium)
                docLimit = FreeDocumentLimit;

            // Use actual storage usage from backend (tracked per-upload)
            double actualUsageMB = subscription?.Features?.StorageUsedMB ?? (documentCount * 0.05);

            UpdateStorageBar(actualUsageMB, storageLimitMB);
            UpdateDocsBar(documentCount, docLimit);
            UpdateCacheSize();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[StorageDataPage] Error loading storage data: {ex.Message}");
            StorageLabel.Text = "Unable to load";
            DocsLabel.Text = "Unable to load";
        }
    }

    private void UpdateStorageBar(double usedMB, int limitMB)
    {
        if (_isPremium)
        {
            StorageLabel.Text = $"{usedMB:F1} MB used";
            StorageProgressBarContainer.IsVisible = false;
            StorageSubLabel.IsVisible = false;
            StorageUnlimitedLabel.IsVisible = true;
        }
        else
        {
            StorageProgressBarContainer.IsVisible = true;
            StorageSubLabel.IsVisible = true;
            StorageUnlimitedLabel.IsVisible = false;

            double ratio = limitMB > 0 ? usedMB / limitMB : 0;
            ratio = Math.Min(ratio, 1.0);
            StorageLabel.Text = $"{usedMB:F1} / {limitMB} MB";

            if (ratio >= 0.85)
            {
                StorageSubLabel.Text = "Storage almost full! Consider upgrading.";
                SetRedTheme(StorageBarStart, StorageBarEnd, StorageBarShadow);
            }
            else if (ratio >= 0.6)
            {
                StorageSubLabel.Text = "Storage usage is moderate.";
                SetOrangeTheme(StorageBarStart, StorageBarEnd, StorageBarShadow);
            }
            else
            {
                StorageSubLabel.Text = $"{limitMB - usedMB:F1} MB remaining";
            }

            SetBarWidth(StorageBar, Math.Max(ratio, 0.03));
        }
    }

    private void UpdateDocsBar(int count, int limit)
    {
        if (_isPremium)
        {
            DocsLabel.Text = $"{count} documents";
            DocsProgressBarContainer.IsVisible = false;
            DocsSubLabel.IsVisible = false;
            DocsUnlimitedLabel.IsVisible = true;
        }
        else
        {
            DocsProgressBarContainer.IsVisible = true;
            DocsUnlimitedLabel.IsVisible = false;
            DocsSubLabel.IsVisible = true;

            double ratio = limit > 0 ? (double)count / limit : 0;
            ratio = Math.Min(ratio, 1.0);
            DocsLabel.Text = $"{count} / {limit}";

            if (count >= limit)
            {
                DocsSubLabel.Text = "Document limit reached!";
                SetRedTheme(DocsBarStart, DocsBarEnd, DocsBarShadow);
            }
            else if (ratio >= 0.8)
            {
                DocsSubLabel.Text = "Document limit almost reached!";
                SetRedTheme(DocsBarStart, DocsBarEnd, DocsBarShadow);
            }
            else
            {
                DocsSubLabel.Text = $"{limit - count} documents remaining";
            }

            SetBarWidth(DocsBar, Math.Max(ratio, 0.03));
        }
    }

    private void SetBarWidth(Border bar, double ratio)
    {
        // Calculate width as fraction of parent. 
        // Parent padding 22*2 = 44, so usable ~width minus padding.
        // We'll use a WidthRequest proportional approach and bind to page width.
        bar.WidthRequest = (DeviceDisplay.MainDisplayInfo.Width / DeviceDisplay.MainDisplayInfo.Density - 84) * ratio;
    }

    private static void SetGoldTheme(GradientStop start, GradientStop end, Shadow shadow)
    {
        start.Color = Color.FromArgb("#c9a84c");
        end.Color = Color.FromArgb("#e8c547");
        shadow.Brush = new SolidColorBrush(Color.FromArgb("#c9a84c"));
    }

    private static void SetRedTheme(GradientStop start, GradientStop end, Shadow shadow)
    {
        start.Color = Color.FromArgb("#ef4444");
        end.Color = Color.FromArgb("#dc2626");
        shadow.Brush = new SolidColorBrush(Color.FromArgb("#ef4444"));
    }

    private static void SetOrangeTheme(GradientStop start, GradientStop end, Shadow shadow)
    {
        start.Color = Color.FromArgb("#f97316");
        end.Color = Color.FromArgb("#fb923c");
        shadow.Brush = new SolidColorBrush(Color.FromArgb("#f97316"));
    }

    private void UpdateCacheSize()
    {
        try
        {
            long totalBytes = 0;
            var cacheDir = FileSystem.CacheDirectory;
            if (Directory.Exists(cacheDir))
            {
                foreach (var file in Directory.GetFiles(cacheDir, "*", SearchOption.AllDirectories))
                {
                    try { totalBytes += new FileInfo(file).Length; }
                    catch { /* skip inaccessible files */ }
                }
            }

            if (totalBytes < 1024)
                CacheSizeLabel.Text = $"{totalBytes} B of cached data";
            else if (totalBytes < 1024 * 1024)
                CacheSizeLabel.Text = $"{totalBytes / 1024.0:F1} KB of cached data";
            else
                CacheSizeLabel.Text = $"{totalBytes / (1024.0 * 1024.0):F1} MB of cached data";
        }
        catch
        {
            CacheSizeLabel.Text = "Unable to calculate cache size";
        }
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }

    private async void OnClearCacheClicked(object sender, EventArgs e)
    {
        bool confirm;
#if ANDROID
        confirm = await ShowClearCacheModalAsync();
#else
        confirm = await this.ShowStyledConfirmAsync(_loc["Storage_ClearCache"],
            _loc["Storage_ClearCacheMsg"],
            _loc["Storage_ClearConfirm"], _loc["Alert_Cancel"],
            isDangerous: true);
#endif

        if (!confirm) return;

        try
        {
            var cacheDir = FileSystem.CacheDirectory;
            if (Directory.Exists(cacheDir))
            {
                foreach (var file in Directory.GetFiles(cacheDir, "*", SearchOption.AllDirectories))
                {
                    try { File.Delete(file); }
                    catch { /* skip locked files */ }
                }
            }
            UpdateCacheSize();
            await this.ShowStyledAlertAsync(_loc["Alert_Done"], _loc["Storage_ClearDone"], _loc["Alert_OK"]);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[StorageDataPage] Error clearing cache: {ex.Message}");
            await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc["Storage_ClearError"], _loc["Alert_OK"]);
        }
    }

    private async void OnExportDocumentsClicked(object sender, EventArgs e)
    {
        bool confirm;
#if ANDROID
        confirm = await ShowExportDocumentsModalAsync();
#else
        confirm = await this.ShowStyledConfirmAsync(_loc["Storage_ExportTitle"],
            _loc["Storage_ExportMsg"],
            _loc["Storage_ExportConfirm"], _loc["Alert_Cancel"]);
#endif

        if (!confirm) return;

        ExportingOverlay.IsVisible = true;

        try
        {
            var zipPath = System.IO.Path.Combine(FileSystem.CacheDirectory, $"Warrancy_Export_{DateTime.Now:yyyyMMdd_HHmmss}.zip");
            var jsonOptions = new JsonSerializerOptions { WriteIndented = true };

            await Task.Run(() =>
            {
                using var zipStream = new System.IO.FileStream(zipPath, System.IO.FileMode.Create);
                using var archive = new ZipArchive(zipStream, ZipArchiveMode.Create, false);

                // Export warranties
                if (WarrantyRepository.Warranties.Count > 0)
                {
                    var entry = archive.CreateEntry("warranties.json");
                    using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                    writer.Write(JsonSerializer.Serialize(WarrantyRepository.Warranties.ToList(), jsonOptions));
                }

                // Export contracts
                if (ContractRepository.Contracts.Count > 0)
                {
                    var entry = archive.CreateEntry("contracts.json");
                    using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                    writer.Write(JsonSerializer.Serialize(ContractRepository.Contracts.ToList(), jsonOptions));
                }

                // Export invoices
                if (InvoiceRepository.Invoices.Count > 0)
                {
                    var entry = archive.CreateEntry("invoices.json");
                    using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                    writer.Write(JsonSerializer.Serialize(InvoiceRepository.Invoices.ToList(), jsonOptions));
                }

                // Export certificates
                if (CertificateRepository.Certificates.Count > 0)
                {
                    var entry = archive.CreateEntry("certificates.json");
                    using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                    writer.Write(JsonSerializer.Serialize(CertificateRepository.Certificates.ToList(), jsonOptions));
                }

                // Export simple file documents
                if (SimpleFileDocumentRepository.FileDocuments.Count > 0)
                {
                    var entry = archive.CreateEntry("files.json");
                    using var writer = new StreamWriter(entry.Open(), Encoding.UTF8);
                    writer.Write(JsonSerializer.Serialize(SimpleFileDocumentRepository.FileDocuments.ToList(), jsonOptions));
                }

                // Export summary
                var summary = new
                {
                    ExportedAt = DateTime.UtcNow,
                    Warranties = WarrantyRepository.Warranties.Count,
                    Contracts = ContractRepository.Contracts.Count,
                    Invoices = InvoiceRepository.Invoices.Count,
                    Certificates = CertificateRepository.Certificates.Count,
                    Files = SimpleFileDocumentRepository.FileDocuments.Count
                };
                var summaryEntry = archive.CreateEntry("export_summary.json");
                using var summaryWriter = new StreamWriter(summaryEntry.Open(), Encoding.UTF8);
                summaryWriter.Write(JsonSerializer.Serialize(summary, jsonOptions));
            });

            ExportingOverlay.IsVisible = false;

            // Share the file via system share sheet
            await Share.Default.RequestAsync(new ShareFileRequest
            {
                Title = "Export Warrancy Documents",
                File = new ShareFile(zipPath)
            });
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[StorageDataPage] Export error: {ex.Message}");
            ExportingOverlay.IsVisible = false;
            await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc["Storage_ExportError"], _loc["Alert_OK"]);
        }
    }

    private async Task<bool> ShowClearCacheModalAsync()
    {
        var modal = new ClearCacheModalPage(
            _loc["Storage_ClearCache"],
            _loc["Storage_ClearCacheMsg"],
            _loc["Storage_ClearConfirm"],
            _loc["Alert_Cancel"]);

        await Navigation.PushModalAsync(modal, false);
        while (Navigation.ModalStack.Contains(modal))
            await Task.Delay(50);

        return modal.WasConfirmed;
    }

    private async Task<bool> ShowExportDocumentsModalAsync()
    {
        var modal = new ClearCacheModalPage(
            _loc["Storage_ExportTitle"],
            _loc["Storage_ExportMsg"],
            _loc["Storage_ExportConfirm"],
            _loc["Alert_Cancel"]);

        await Navigation.PushModalAsync(modal, false);
        while (Navigation.ModalStack.Contains(modal))
            await Task.Delay(50);

        return modal.WasConfirmed;
    }

    private sealed class ClearCacheModalPage : ContentPage
    {
        public bool WasConfirmed { get; private set; }

        public ClearCacheModalPage(string title, string message, string clearText, string cancelText)
        {
            BackgroundColor = Color.FromArgb("#DD000000");
            Padding = 0;

            var root = new Grid
            {
                HorizontalOptions = LayoutOptions.Fill,
                VerticalOptions = LayoutOptions.Fill
            };

            var clearButton = BuildActionButton(clearText, async () => await CloseAsync(true));
            clearButton.Margin = new Thickness(16, 14, 16, 0);

            var cancelButton = BuildCancelButton(cancelText, async () => await CloseAsync(false));

            var dialog = new Border
            {
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center,
                WidthRequest = 300,
                StrokeShape = new RoundRectangle { CornerRadius = 22 },
                StrokeThickness = 1,
                Stroke = new SolidColorBrush(Color.FromArgb("#3d2070")),
                Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(0, 1),
                    GradientStops =
                    {
                        new GradientStop(Color.FromArgb("#1a1040"), 0.0f),
                        new GradientStop(Color.FromArgb("#110b2d"), 0.5f),
                        new GradientStop(Color.FromArgb("#0c0820"), 1.0f)
                    }
                },
                Shadow = new Shadow
                {
                    Brush = new SolidColorBrush(Color.FromArgb("#000000")),
                    Offset = new Point(0, 8),
                    Radius = 32,
                    Opacity = 0.6f
                },
                Content = new VerticalStackLayout
                {
                    Spacing = 0,
                    Children =
                    {
                        BuildTitle(title),
                        BuildDivider(),
                        BuildMessage(message),
                        clearButton,
                        cancelButton
                    }
                }
            };

            root.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await CloseAsync(false))
            });

            dialog.GestureRecognizers.Add(new TapGestureRecognizer());
            root.Children.Add(dialog);
            Content = root;
        }

        private async Task CloseAsync(bool confirmed)
        {
            WasConfirmed = confirmed;
            await Navigation.PopModalAsync(false);
        }

        private static Label BuildTitle(string text)
        {
            var label = new Label
            {
                Text = text,
                FontSize = 18,
                FontAttributes = FontAttributes.Bold,
                TextColor = Color.FromArgb("#c4b5fd"),
                HorizontalTextAlignment = TextAlignment.Center,
                Margin = new Thickness(22, 18, 22, 0)
            };

            label.Shadow = new Shadow
            {
                Brush = new SolidColorBrush(Color.FromArgb("#7c3aed")),
                Offset = new Point(0, 0),
                Radius = 10,
                Opacity = 0.5f
            };

            return label;
        }

        private static View BuildDivider()
        {
            return new Grid
            {
                HeightRequest = 1.5,
                Margin = new Thickness(18, 12, 18, 0),
                Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 0),
                    GradientStops =
                    {
                        new GradientStop(Colors.Transparent, 0.0f),
                        new GradientStop(Color.FromArgb("#4c1d95"), 0.15f),
                        new GradientStop(Color.FromArgb("#7c3aed"), 0.5f),
                        new GradientStop(Color.FromArgb("#4c1d95"), 0.85f),
                        new GradientStop(Colors.Transparent, 1.0f)
                    }
                }
            };
        }

        private static Label BuildMessage(string text)
        {
            return new Label
            {
                Text = text,
                FontSize = 12,
                TextColor = Color.FromArgb("#64748b"),
                HorizontalTextAlignment = TextAlignment.Center,
                LineBreakMode = LineBreakMode.WordWrap,
                Margin = new Thickness(22, 8, 22, 0)
            };
        }

        private static Border BuildActionButton(string text, Func<Task> onTap)
        {
            var button = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 100 },
                StrokeThickness = 1,
                Stroke = new SolidColorBrush(Color.FromArgb("#25ffffff")),
                BackgroundColor = Color.FromArgb("#10ffffff"),
                Padding = new Thickness(0, 12),
                Content = new Label
                {
                    Text = text,
                    FontSize = 14,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#e0e7ff"),
                    HorizontalOptions = LayoutOptions.Center
                }
            };

            button.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await onTap())
            });

            return button;
        }

        private static Border BuildCancelButton(string text, Func<Task> onTap)
        {
            var button = new Border
            {
                StrokeShape = new RoundRectangle { CornerRadius = 100 },
                StrokeThickness = 1.5,
                Margin = new Thickness(16, 12, 16, 18),
                HeightRequest = 44,
                Background = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 1),
                    GradientStops =
                    {
                        new GradientStop(Color.FromArgb("#1e1b4b"), 0.0f),
                        new GradientStop(Color.FromArgb("#1e1a3a"), 1.0f)
                    }
                },
                Stroke = new LinearGradientBrush
                {
                    StartPoint = new Point(0, 0),
                    EndPoint = new Point(1, 0),
                    GradientStops =
                    {
                        new GradientStop(Color.FromArgb("#4f46e5"), 0.0f),
                        new GradientStop(Color.FromArgb("#7c3aed"), 0.5f),
                        new GradientStop(Color.FromArgb("#4f46e5"), 1.0f)
                    }
                },
                Shadow = new Shadow
                {
                    Brush = new SolidColorBrush(Color.FromArgb("#7c3aed")),
                    Offset = new Point(0, 4),
                    Radius = 14,
                    Opacity = 0.2f
                },
                Content = new Label
                {
                    Text = text,
                    FontSize = 15,
                    FontAttributes = FontAttributes.Bold,
                    TextColor = Color.FromArgb("#a5b4fc"),
                    HorizontalOptions = LayoutOptions.Fill,
                    HorizontalTextAlignment = TextAlignment.Center,
                    VerticalOptions = LayoutOptions.Center,
                    LineBreakMode = LineBreakMode.NoWrap
                }
            };

            button.GestureRecognizers.Add(new TapGestureRecognizer
            {
                Command = new Command(async () => await onTap())
            });

            return button;
        }
    }
}
