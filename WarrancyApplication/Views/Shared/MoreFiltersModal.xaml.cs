using Microsoft.Maui.Controls;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Shared;

/// <summary>
/// A modal bottom-sheet page used on Android as a replacement for the in-page
/// MoreFiltersOverlay (which has rendering/InputTransparent issues on Android).
/// Follows the same pattern as <see cref="AddDocumentModal"/>.
/// </summary>
public partial class MoreFiltersModal : ContentPage
{
    // ── Chip colours (same values as AllItemsPage) ──
    private static readonly Color ChipOnBg     = Color.FromArgb("#3d2580");
    private static readonly Color ChipOnStroke  = Color.FromArgb("#7c6cf5");
    private static readonly Color ChipOnText    = Color.FromArgb("#e8e0ff");
    private static readonly Color ChipOffBg     = Color.FromArgb("#38a78bfa");
    private static readonly Color ChipOffStroke = Color.FromArgb("#55a78bfa");
    private static readonly Color ChipOffText   = Color.FromArgb("#c4b5fd");

    private readonly LocalizationService _loc = LocalizationService.Instance;

    // ── Result state (read by caller after modal closes) ──
    public bool WasApplied { get; private set; }
    public bool WasCleared { get; private set; }

    public int  SortOption { get; private set; }
    public HashSet<string> StatusFilters { get; private set; } = new();
    public HashSet<string> DocTypeFilters { get; private set; } = new();
    public string? DateFilter { get; private set; }
    public DateTime? DateFrom { get; private set; }
    public DateTime? DateTo { get; private set; }

    private bool _autoOpenToPicker = false;

    // ── Swipe-to-dismiss ──
    private double _startY;
    private const double SwipeThreshold = 120;

    public MoreFiltersModal(
        int sortOption,
        HashSet<string> statusFilters,
        HashSet<string> docTypeFilters,
        string? dateFilter,
        DateTime? dateFrom,
        DateTime? dateTo)
    {
        InitializeComponent();

        // Copy incoming state so the caller's originals aren't mutated
        SortOption     = sortOption;
        StatusFilters  = new HashSet<string>(statusFilters);
        DocTypeFilters = new HashSet<string>(docTypeFilters);
        DateFilter     = dateFilter;
        DateFrom       = dateFrom;
        DateTo         = dateTo;

        if (dateFrom.HasValue) FromDatePicker.Date = dateFrom.Value;
        if (dateTo.HasValue)   ToDatePicker.Date   = dateTo.Value;

        Loaded += OnPageLoaded;
        SyncAllChips();
        ApplyLocalization();
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Localization
    // ─────────────────────────────────────────────────────────────────────────
    private void ApplyLocalization()
    {
        FilterSortTitleLabel.Text = _loc["AllItems_FilterSort"];
        FilterClearAllLabel.Text  = _loc["AllItems_ClearAll"];

        if (FindByName("SheetSortByLabel")       is Label sortByLbl)   sortByLbl.Text   = _loc["AllItems_SortBy"];
        if (FindByName("SheetStatusSectionLabel") is Label statusLbl)   statusLbl.Text   = _loc["AllItems_Status"];
        if (FindByName("SheetDocTypeSectionLabel") is Label docTypeLbl) docTypeLbl.Text  = _loc["AllItems_DocType"];
        if (FindByName("SheetDateRangeLabel")     is Label dateRangeLbl) dateRangeLbl.Text = _loc["AllItems_ExpiryRange"];
        if (FindByName("SheetFromLabel")          is Label fromLbl)     fromLbl.Text     = _loc["AllItems_From"];
        if (FindByName("SheetToLabel")            is Label toLbl)       toLbl.Text       = _loc["AllItems_To"];
        if (FindByName("SheetApplyFiltersLabel")  is Label applyLbl)    applyLbl.Text    = _loc["AllItems_ApplyFilters"];

        if (SortNewestChip?.Content     is Label snl)   snl.Text   = _loc["AllItems_SortNewest"];
        if (SortOldestChip?.Content     is Label sol)   sol.Text   = _loc["AllItems_SortOldest"];
        if (SortAZChip?.Content         is Label sazl)  sazl.Text  = _loc["AllItems_SortAZ"];
        if (SortZAChip?.Content         is Label szal)  szal.Text  = _loc["AllItems_SortZA"];
        if (SortExpirySoonChip?.Content  is Label sesl)  sesl.Text  = _loc["AllItems_SortExpirySoonest"];
        if (SortExpiryLatestChip?.Content is Label sell)  sell.Text  = _loc["AllItems_SortExpiryLatest"];

        if (StatusAllChip?.Content      is Label ssall)  ssall.Text  = _loc["AllItems_All"];
        if (StatusActiveChip?.Content   is Label ssact)  ssact.Text  = _loc["AllItems_Active"];
        if (StatusExpiringChip?.Content is Label ssexp)  ssexp.Text  = _loc["AllItems_Expiring"];
        if (StatusOverdueChip?.Content  is Label ssovd)  ssovd.Text  = _loc["AllItems_Overdue"];
        if (StatusExpiredChip?.Content  is Label ssexd)  ssexd.Text  = _loc["AllItems_Expired"];

        if (TypeWarrantyChip?.Content   is Label twcl)  twcl.Text   = _loc["AllItems_Warranties"];
        if (TypeContractChip?.Content   is Label tccl)  tccl.Text   = _loc["AllItems_Contracts"];
        if (TypeInvoiceChip?.Content    is Label ticl)  ticl.Text   = _loc["AllItems_Invoices"];
        if (TypeCertificateChip?.Content is Label tcert) tcert.Text  = _loc["AllItems_Certificates"];
        if (TypeTemplateChip?.Content   is Label ttcl)  ttcl.Text   = _loc["AllItems_Templates"];
        if (TypeOtherChip?.Content      is Label tocl)  tocl.Text   = _loc["AllItems_Other"];

        if (DateWeekChip?.Content   is Label dwcl)  dwcl.Text  = _loc["AllItems_ThisWeek"];
        if (DateMonthChip?.Content  is Label dmcl)  dmcl.Text  = _loc["AllItems_ThisMonth"];
        if (DateYearChip?.Content   is Label dycl)  dycl.Text  = _loc["AllItems_ThisYear"];
        if (DateCustomChip?.Content is Label dccl)  dccl.Text  = _loc["AllItems_CustomRange"];
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Entrance animation (matches AddDocumentModal)
    // ─────────────────────────────────────────────────────────────────────────
    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        if (ModalBorder == null) return;

        ModalBorder.TranslationY = 700;
        ModalBorder.Opacity = 0;

        await Task.WhenAll(
            ModalBorder.TranslateTo(0, 0, 350, Easing.CubicOut),
            ModalBorder.FadeTo(1, 300, Easing.CubicIn)
        );
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Pan / swipe to dismiss
    // ─────────────────────────────────────────────────────────────────────────
    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (ModalBorder == null) return;

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _startY = ModalBorder.TranslationY;
                break;

            case GestureStatus.Running:
                var newY = _startY + e.TotalY;
                if (newY > 0)
                {
                    ModalBorder.TranslationY = newY;
                    ModalBorder.Opacity = Math.Max(0.3, 1.0 - newY / 600.0);
                }
                break;

            case GestureStatus.Completed:
                if (ModalBorder.TranslationY > SwipeThreshold)
                {
                    // Cancelled – don't apply
                    _ = CloseModalWithAnimation();
                }
                else
                {
                    _ = Task.WhenAll(
                        ModalBorder.TranslateTo(0, 0, 280, Easing.SpringOut),
                        ModalBorder.FadeTo(1, 200)
                    );
                }
                break;

            case GestureStatus.Canceled:
                _ = Task.WhenAll(
                    ModalBorder.TranslateTo(0, 0, 200, Easing.SpringOut),
                    ModalBorder.FadeTo(1, 200)
                );
                break;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Backdrop / Apply / Clear
    // ─────────────────────────────────────────────────────────────────────────
    private async void OnBackgroundTapped(object sender, TappedEventArgs e)
        => await CloseModalWithAnimation();

    private async void OnApplyTapped(object sender, TappedEventArgs e)
    {
        if (DateFilter != null)
        {
            DateFrom = FromDatePicker.Date;
            DateTo   = ToDatePicker.Date;
        }
        else
        {
            DateFrom = null;
            DateTo   = null;
        }

        WasApplied = true;
        await CloseModalWithAnimation();
    }

    private async void OnClearAllTapped(object sender, TappedEventArgs e)
    {
        SortOption = 0;
        StatusFilters.Clear();
        DocTypeFilters.Clear();
        DateFilter = null;
        DateFrom   = null;
        DateTo     = null;

        WasCleared = true;
        WasApplied = true; // treat clear as an apply action
        await CloseModalWithAnimation();
    }

    private async Task CloseModalWithAnimation()
    {
        if (ModalBorder != null)
        {
            await Task.WhenAll(
                ModalBorder.TranslateTo(0, 700, 300, Easing.CubicIn),
                ModalBorder.FadeTo(0, 250, Easing.CubicIn)
            );
        }

        await Navigation.PopModalAsync(false);
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Sort chip handlers
    // ─────────────────────────────────────────────────────────────────────────
    private void OnSortNewestTapped(object s, TappedEventArgs e)      { SortOption = SortOption == 1 ? 0 : 1; SyncAllChips(); }
    private void OnSortOldestTapped(object s, TappedEventArgs e)      { SortOption = SortOption == 2 ? 0 : 2; SyncAllChips(); }
    private void OnSortAZTapped(object s, TappedEventArgs e)          { SortOption = SortOption == 3 ? 0 : 3; SyncAllChips(); }
    private void OnSortZATapped(object s, TappedEventArgs e)          { SortOption = SortOption == 4 ? 0 : 4; SyncAllChips(); }
    private void OnSortExpirySoonTapped(object s, TappedEventArgs e)  { SortOption = SortOption == 5 ? 0 : 5; SyncAllChips(); }
    private void OnSortExpiryLatestTapped(object s, TappedEventArgs e){ SortOption = SortOption == 6 ? 0 : 6; SyncAllChips(); }

    // ─────────────────────────────────────────────────────────────────────────
    // Status chip handlers
    // ─────────────────────────────────────────────────────────────────────────
    private void OnStatusAllTapped(object s, TappedEventArgs e)      { StatusFilters.Clear(); SyncAllChips(); }
    private void OnStatusActiveTapped(object s, TappedEventArgs e)   { Toggle(StatusFilters, "Active"); SyncAllChips(); }
    private void OnStatusExpiringTapped(object s, TappedEventArgs e) { Toggle(StatusFilters, "Expiring"); SyncAllChips(); }
    private void OnStatusOverdueTapped(object s, TappedEventArgs e)  { Toggle(StatusFilters, "Overdue"); SyncAllChips(); }
    private void OnStatusExpiredTapped(object s, TappedEventArgs e)  { Toggle(StatusFilters, "Expired"); SyncAllChips(); }

    // ─────────────────────────────────────────────────────────────────────────
    // Doc-type chip handlers
    // ─────────────────────────────────────────────────────────────────────────
    private void OnTypeWarrantyTapped(object s, TappedEventArgs e)    { Toggle(DocTypeFilters, "Warranty"); SyncAllChips(); }
    private void OnTypeContractTapped(object s, TappedEventArgs e)    { Toggle(DocTypeFilters, "Contract"); SyncAllChips(); }
    private void OnTypeInvoiceTapped(object s, TappedEventArgs e)     { Toggle(DocTypeFilters, "Invoice"); SyncAllChips(); }
    private void OnTypeCertificateTapped(object s, TappedEventArgs e) { Toggle(DocTypeFilters, "Certificate"); SyncAllChips(); }
    private void OnTypeTemplateTapped(object s, TappedEventArgs e)    { Toggle(DocTypeFilters, "Template"); SyncAllChips(); }
    private void OnTypeOtherTapped(object s, TappedEventArgs e)       { Toggle(DocTypeFilters, "Attachment"); SyncAllChips(); }

    // ─────────────────────────────────────────────────────────────────────────
    // Date range chip handlers
    // ─────────────────────────────────────────────────────────────────────────
    private void OnDateWeekTapped(object s, TappedEventArgs e)
    {
        DateFilter = DateFilter == "Week" ? null : "Week";
        if (DateFilter == "Week")
        {
            var now = DateTime.Now;
            var start = now.AddDays(-(int)now.DayOfWeek + (int)DayOfWeek.Monday);
            FromDatePicker.Date = start;
            ToDatePicker.Date   = start.AddDays(6);
        }
        SyncAllChips();
    }

    private void OnDateMonthTapped(object s, TappedEventArgs e)
    {
        DateFilter = DateFilter == "Month" ? null : "Month";
        if (DateFilter == "Month")
        {
            var now = DateTime.Now;
            FromDatePicker.Date = new DateTime(now.Year, now.Month, 1);
            ToDatePicker.Date   = new DateTime(now.Year, now.Month, DateTime.DaysInMonth(now.Year, now.Month));
        }
        SyncAllChips();
    }

    private void OnDateYearTapped(object s, TappedEventArgs e)
    {
        DateFilter = DateFilter == "Year" ? null : "Year";
        if (DateFilter == "Year")
        {
            FromDatePicker.Date = new DateTime(DateTime.Now.Year, 1, 1);
            ToDatePicker.Date   = new DateTime(DateTime.Now.Year, 12, 31);
        }
        SyncAllChips();
    }

    private async void OnDateCustomTapped(object s, TappedEventArgs e)
    {
        if (DateFilter == "Custom")
        {
            // Already active — collapse and deselect
            DateFilter = null;
            _autoOpenToPicker = false;
            SetDateBorderHighlight(FromBorder, false);
            SetDateBorderHighlight(ToBorder, false);
            SyncAllChips();
            return;
        }

        DateFilter = "Custom";
        SyncAllChips();
        _autoOpenToPicker = true;
        SetDateBorderHighlight(FromBorder, true);
        SetDateBorderHighlight(ToBorder, false);
        await Task.Delay(150);
        FromDatePicker.Unfocus();
        await Task.Delay(50);
        FromDatePicker.Focus();
    }

    private void OnFromDateSelected(object s, DateChangedEventArgs e)
    {
        SetDateBorderHighlight(FromBorder, false);
        if (!_autoOpenToPicker) return;
        _autoOpenToPicker = false;
        SetDateBorderHighlight(ToBorder, true);
        ToDatePicker.Focus();
    }

    private void OnToDateSelected(object s, DateChangedEventArgs e)
    {
        SetDateBorderHighlight(ToBorder, false);
    }

    private static void SetDateBorderHighlight(Border b, bool highlight)
    {
        b.Stroke          = new SolidColorBrush(highlight ? Color.FromArgb("#a5b4fc") : Color.FromArgb("#4f46e5"));
        b.BackgroundColor = highlight ? Color.FromArgb("#2d2b6b") : Color.FromArgb("#1e1b4b");
        b.StrokeThickness = highlight ? 2 : 1;
    }

    // ─────────────────────────────────────────────────────────────────────────
    // Chip visual sync
    // ─────────────────────────────────────────────────────────────────────────
    private void SyncAllChips()
    {
        StyleChip(SortNewestChip,      SortOption == 1);
        StyleChip(SortOldestChip,      SortOption == 2);
        StyleChip(SortAZChip,          SortOption == 3);
        StyleChip(SortZAChip,          SortOption == 4);
        StyleChip(SortExpirySoonChip,  SortOption == 5);
        StyleChip(SortExpiryLatestChip,SortOption == 6);

        bool noStatus = StatusFilters.Count == 0;
        StyleChip(StatusAllChip,      noStatus);
        StyleChip(StatusActiveChip,   StatusFilters.Contains("Active"));
        StyleChip(StatusExpiringChip, StatusFilters.Contains("Expiring"));
        StyleChip(StatusOverdueChip,  StatusFilters.Contains("Overdue"));
        StyleChip(StatusExpiredChip,  StatusFilters.Contains("Expired"));

        StyleChip(TypeWarrantyChip,    DocTypeFilters.Contains("Warranty"));
        StyleChip(TypeContractChip,    DocTypeFilters.Contains("Contract"));
        StyleChip(TypeInvoiceChip,     DocTypeFilters.Contains("Invoice"));
        StyleChip(TypeCertificateChip, DocTypeFilters.Contains("Certificate"));
        StyleChip(TypeTemplateChip,    DocTypeFilters.Contains("Template"));
        StyleChip(TypeOtherChip,       DocTypeFilters.Contains("Attachment"));

        StyleChip(DateWeekChip,   DateFilter == "Week");
        StyleChip(DateMonthChip,  DateFilter == "Month");
        StyleChip(DateYearChip,   DateFilter == "Year");
        StyleChip(DateCustomChip, DateFilter == "Custom");

        CustomDateGrid.IsVisible = (DateFilter == "Custom");
    }

    private static void StyleChip(Border chip, bool active)
    {
        if (chip == null) return;
        chip.BackgroundColor = active ? ChipOnBg    : ChipOffBg;
        chip.Stroke          = active ? new SolidColorBrush(ChipOnStroke) : new SolidColorBrush(ChipOffStroke);
        if (chip.Content is Label lbl)
            lbl.TextColor = active ? ChipOnText : ChipOffText;
    }

    private static void Toggle(HashSet<string> set, string value)
    {
        if (!set.Remove(value))
            set.Add(value);
    }
}
