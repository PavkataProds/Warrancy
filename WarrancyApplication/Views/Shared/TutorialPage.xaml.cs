using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Shared;

public partial class TutorialPage : ContentPage
{
    private const int TotalSlides = 6;
    private int _current = 0;
    private bool _navigating = false;
    private CancellationTokenSource? _animCts;

    // Convenience alias
    private bool IsBg => LocalizationService.Instance.CurrentLanguage == "bg";

    // ── Slide content (language-resolved at construction time) ──────────────
    private record SlideContent(string Title, string Desc);

    private SlideContent[] _slides = null!;

    public TutorialPage()
    {
        InitializeComponent();
        BuildSlideContent();
        ApplySlideTexts();
        UpdateNav();
    }

    private void BuildSlideContent()
    {
        bool bg = IsBg;
        _slides = new SlideContent[TotalSlides]
        {
            // 0 — Welcome
            new(
                bg ? "Добре дошли в Warrancy"       : "Welcome to Warrancy",
                bg ? "Личният ви дигитален архив за документи.\nГаранции, договори, сертификати и фактури — всичко на едно сигурно място."
                   : "Your personal document vault.\nWarranties, contracts, certificates and invoices — all in one secure place."
            ),
            // 1 — Home
            new(
                bg ? "Начало" : "Home",
                bg ? "Три начина за добавяне на документ от началния екран."
                   : "Three ways to add a document from the home screen."
            ),
            // 2 — All Items
            new(
                bg ? "Всички документи"  : "All Documents",
                bg ? "Разглеждайте и търсете в целия си архив. Прилагайте филтри по вид или статус."
                   : "Browse and search your entire archive. Apply filters by type or expiry status."
            ),
            // 3 — Inbox
            new(
                bg ? "Входяща кутия"  : "Inbox",
                bg ? "Навременни сигнали за изтичащи документи — с приоритети и гъвкаво управление."
                   : "Timely alerts for expiring documents — with priority levels and flexible control."
            ),
            // 4 — Profile
            new(
                bg ? "Профил и настройки"  : "Profile & Settings",
                bg ? "Управлявайте акаунта, сменете езика, настройте известията и следете използваното пространство."
                   : "Manage your account, change the language, adjust notifications and monitor your storage usage."
            ),
            // 5 — Tab bar spotlight
            new(
                bg ? "Навигация"  : "Navigation",
                bg ? "Четирите раздела в долната лента ви дават бърз достъп до всяка секция на приложението."
                   : "The four tabs at the bottom give you quick access to every section of the app."
            ),
        };
    }

    private void ApplySlideTexts()
    {
        bool bg = IsBg;

        // Slide 0
        S0Title.Text = _slides[0].Title;
        S0Desc.Text  = _slides[0].Desc;
        HeroBadgeLabel.Text  = bg ? "AI · Управление на документи" : "AI · Document Management";
        ExpiryCardTitle.Text = bg ? "Проследяване на изтичания" : "Expiration Tracking";
        ExpiryCardDesc.Text  = bg ? "Следете всеки срок на изтичане" : "Track every expiry date with ease";
        ExpiryDot0.Text      = bg ? "Активни" : "Active";
        ExpiryDot1.Text      = bg ? "Изтичащи" : "Expiring";
        ExpiryDot2.Text      = bg ? "Изтекли" : "Expired";
        DocTypesTitle.Text   = bg ? "6 типа документи" : "6 Document Types";
        DocTypesDesc.Text    = bg ? "Всичко на едно място" : "Everything in one place";
        DocChip0.Text        = bg ? "Гаранция" : "Warranty";
        DocChip1.Text        = bg ? "Договор" : "Contract";
        DocChip2.Text        = bg ? "Фактура" : "Invoice";
        DocChip3.Text        = bg ? "Сертификат" : "Certificate";
        DocChip4.Text        = bg ? "Файл" : "File";
        DocChip5.Text        = bg ? "Шаблон" : "Template";
        AiCardTitle.Text     = bg ? "AI Сканиране" : "AI Document Scanning";
        AiCardDesc.Text      = bg ? "Сканирайте всеки документ за секунди" : "Scan any document in seconds";
        AiConfidenceLabel.Text = bg ? "AI увереност" : "AI Confidence";
        AiConfidencePct.Text   = "98%";
        AiChip0.Text         = bg ? "Продукт" : "Product";
        AiChip1.Text         = bg ? "Дата" : "Date";
        AiChip2.Text         = bg ? "Сума" : "Amount";
        AiChip3.Text         = bg ? "Сериен №" : "Serial No";

        // Slide 1 — Home / Add Document
        S1Title.Text = bg ? "Начало" : "Home";
        S1Desc.Text  = bg
            ? "Три начина за добавяне на документ — ръчно, чрез шаблон или с AI сканиране."
            : "Three ways to add a document — manually, via template, or with AI scanning.";
        S1AddDocSectionLabel.Text = bg ? "Добавяне на документ" : "Add Document";
        S1AddDocExplain.Text = bg
            ? "Попълнете полетата ръчно, прикачете снимка и запазете документа."
            : "Fill in the fields manually, attach a photo, and save the document.";
        S1AddDocPhoneTitle.Text = bg ? "Нов документ" : "New Document";
        S1AddDocTypeLabel.Text  = bg ? "Гаранция" : "Warranty";
        S1AddDocField1Label.Text = bg ? "Продукт" : "Product";
        S1AddDocField2Label.Text = bg ? "Дата на покупка" : "Purchase Date";
        S1AddDocField3Label.Text = bg ? "Гаранция до" : "Expiry Date";
        S1AddDocSaveLabel.Text   = bg ? "Запази документа" : "Save Document";
        S1ProBadgeLabel.Text = bg ? "Добавяне на шаблон" : "Add from Template";
        S1Step1Label.Text = bg ? "1. Дефинирай" : "1. Define";
        S1Step2Label.Text = bg ? "2. Запази"     : "2. Save";
        S1Step3Label.Text = bg ? "3. Попълни"    : "3. Fill";
        S1Step1Desc.Text = bg ? "Създайте шаблон с полета по избор — текст, дата, число." : "Create a template with fields of your choice — text, date, number.";
        S1Step2Desc.Text = bg ? "Запазете шаблона веднъж и го използвайте многократно." : "Save the template once and reuse it as many times as you need.";
        S1Step3Desc.Text = bg ? "Изберете шаблона и попълнете данните за новия документ." : "Pick the template and fill in the data for the new document.";
        S1AiSectionLabel.Text = bg ? "AI Сканиране" : "AI Scanning";
        S1AiExplain.Text = bg
            ? "Насочете камерата към всеки документ. AI разпознава продукта, датите и серийния номер — без да пишете нищо."
            : "Point your camera at any document. AI detects the product, dates and serial number — no typing needed.";
        ScanStatusLabel.Text = bg ? "Сканиране…" : "Scanning…";
        AiSaveLabel.Text     = bg ? "Запази документа" : "Save Document";

        // Slide 2
        S2Title.Text         = _slides[2].Title;
        S2Desc.Text          = _slides[2].Desc;
        S2BadgeLabel.Text    = bg ? "Архив на документи" : "Document Archive";
        S2PhoneTitle.Text    = bg ? "Всички документи" : "All Documents";
        S2PhoneSubtitle.Text = bg ? "Целият ви архив" : "Your entire archive";
        S2SearchHint.Text    = bg ? "Търсете документи..." : "Search documents...";
        S2ChipAllLabel.Text       = bg ? "Всички" : "All";
        S2ChipActiveLabel.Text    = bg ? "Активни" : "Active";
        S2ChipExpiringLabel.Text  = bg ? "Изтичащи" : "Expiring";
        S2ChipExpiredLabel.Text   = bg ? "Изтекли" : "Expired";
        S2TipSearchTitle.Text = bg ? "Търсачка" : "Search Bar";
        S2TipSearch.Text = bg
            ? "Намирайте документи мигновено по име, тип или дата на изтичане."
            : "Find any document instantly by name, type, or expiry date.";
        S2TipFiltersTitle.Text = bg ? "Филтри" : "Filters";
        S2TipFilters.Text = bg
            ? "Превключвайте между Всички, Активни, Изтичащи и Изтекли с едно докосване."
            : "Switch between All, Active, Expiring, and Expired with a single tap.";
        S2TipFabTitle.Text = bg ? "Меню с опции" : "Options Menu";
        S2TipLabel.Text = bg
            ? "Натиснете ⋮ до всеки документ, за да го редактирате или изтриете."
            : "Tap ⋮ next to any document to edit or delete it.";
        S2MenuEdit.Text   = bg ? "Редактирай" : "Edit";
        S2MenuDelete.Text = bg ? "Изтрий" : "Delete";

        // Slide 3
        S3Title.Text    = _slides[3].Title;
        S3Desc.Text     = _slides[3].Desc;
        ChipAll.Text     = bg ? "Всички" : "All";
        ChipUnread.Text  = bg ? "Непрочетени" : "Unread";
        ChipExpiring.Text = bg ? "Изтичащи" : "Expiring";

        S3FriendlyLabel.Text    = bg ? "30 дни — Приятелско напомняне"  : "30 days — Friendly reminder";
        S3ActionLabel.Text      = bg ? "14 дни — Необходимо действие"   : "14 days — Action needed";
        S3UrgentAlertLabel.Text = bg ? "1 ден — Спешен сигнал"          : "1 day — Urgent alert";

        S3ProfileMockHeader.Text  = bg ? "Известия"      : "Notifications";
        S3MockWarrantyLabel.Text  = bg ? "Гаранции"      : "Warranties";
        S3MockInvoiceLabel.Text   = bg ? "Фактури"        : "Invoices";
        S3MockCertLabel.Text      = bg ? "Сертификати"   : "Certificates";
        S3ProfileTipLabel.Text    = bg
            ? "Настройте в Профил → Известия"
            : "Customize in Profile → Notifications";

        // Slide 4
        S4Title.Text         = _slides[4].Title;
        S4Desc.Text          = _slides[4].Desc;
        S4UpgradeLabel.Text        = bg ? "Надграждане към Premium" : "Upgrade to Premium";
        ProfileMenuLang.Text       = bg ? "Език и регион" : "Language & Region";
        ProfileMenuNotif.Text      = bg ? "Известия" : "Notifications";
        ProfileMenuStorage.Text    = bg ? "Хранилище" : "Storage";
        ProfileMenuSupport.Text    = bg ? "Поддръжка" : "Support";
        S4AvatarPickerLabel.Text   = bg ? "Изберете аватар" : "Choose an avatar";
        S4ProfileFeatureTitle.Text = bg ? "Профил и снимка" : "Profile & Photo";
        S4ProfileFeature.Text      = bg
            ? "Докоснете иконата за редактиране, за да актуализирате снимката, името и личната си информация."
            : "Tap the edit button to update your profile picture, display name and personal info.";
        S4SupportFeatureTitle.Text = bg ? "Поддръжка" : "Support";
        S4SupportFeature.Text      = bg
            ? "Изпратете тикет директно от приложението — опишете проблем, предложете функция или споделете обратна връзка."
            : "Submit a ticket directly from the app — report a bug, request a feature, or share feedback.";
        S4SubFeatureTitle.Text = bg ? "Абонамент" : "Subscription";
        S4SubFeature.Text      = bg
            ? "Отключете шаблони, AI сканиране и неограничено съхранение — всичко на едно място."
            : "Unlock templates, AI scanning and unlimited storage — everything in one place.";  

        // Slide 5
        S5Title.Text = _slides[5].Title;
        S5Desc.Text  = _slides[5].Desc;
        TabLabel0.Text = bg ? "Начало"  : "Home";
        TabLabel1.Text = bg ? "Архив"   : "Archive";
        TabLabel2.Text = bg ? "Входящи" : "Inbox";
        TabLabel3.Text = bg ? "Профил"  : "Profile";
        S5Tip.Text = bg ? "Докоснете раздел, за да превключите"
                        : "Tap a tab to switch sections";

        // Nav button labels
        BackLabel.Text = bg ? "Назад" : "Back";
    }

    // ── Navigation ──────────────────────────────────────────────────────────

    private View[] AllSlides => new View[] { Slide0, Slide1, Slide2, Slide3, Slide4, Slide5 };
    private Border[] AllDots  => new Border[] { Dot0, Dot1, Dot2, Dot3, Dot4, Dot5 };

    private void UpdateNav()
    {
        bool isFirst = _current == 0;
        bool isLast  = _current == TotalSlides - 1;

        StepLabel.Text    = $"{_current + 1} / {TotalSlides}";
        SkipLabel.IsVisible = !isLast;

        bool bg = IsBg;
        NextLabel.Text = isLast ? (bg ? "Готово" : "Get Started") : (bg ? "Напред" : "Next");
        NextArrow.Text = isLast ? "✓" : ""; // checkmark on last, FluentUI arrow_right otherwise
        NextArrow.FontFamily = isLast ? null : "FluentUI";

        BackButton.IsVisible = !isFirst;
        if (isFirst)
        {
            NextButton.SetValue(Grid.ColumnProperty, 0);
            NextButton.SetValue(Grid.ColumnSpanProperty, 2);
        }
        else
        {
            NextButton.SetValue(Grid.ColumnProperty, 1);
            NextButton.SetValue(Grid.ColumnSpanProperty, 1);
        }

        // Dots
        for (int i = 0; i < AllDots.Length; i++)
        {
            bool active = i == _current;
            AllDots[i].BackgroundColor = active ? Color.FromArgb("#818cf8") : Color.FromArgb("#2d1f5e");
            AllDots[i].WidthRequest    = active ? 22 : 7;
            AllDots[i].HeightRequest   = active ? 7  : 7;
        }
    }

    private async Task GoToSlide(int index, bool forward)
    {
        if (_navigating) return;
        _navigating = true;

        // Stop current animations
        _animCts?.Cancel();
        _animCts = new CancellationTokenSource();

        var leaving = AllSlides[_current];
        var arriving = AllSlides[index];

        double w = Width > 0 ? Width : 390;
        arriving.TranslationX = forward ? w : -w;
        arriving.Opacity = 0;
        arriving.IsVisible = true;

        await Task.WhenAll(
            leaving.TranslateTo(forward ? -w : w, 0, 280, Easing.CubicIn),
            leaving.FadeTo(0, 200),
            arriving.TranslateTo(0, 0, 280, Easing.CubicOut),
            arriving.FadeTo(1, 280)
        );

        leaving.IsVisible = false;
        leaving.TranslationX = 0;
        leaving.Opacity = 1;

        _current = index;
        UpdateNav();
        _navigating = false;

        // Start per-slide animation
        _ = RunSlideAnimationAsync(_animCts.Token);
    }

    private async void OnNextTapped(object? sender, TappedEventArgs e)
    {
        if (_current < TotalSlides - 1)
            await GoToSlide(_current + 1, forward: true);
        else
            DismissTutorial();
    }

    private async void OnBackTapped(object? sender, TappedEventArgs e)
    {
        if (_current > 0)
            await GoToSlide(_current - 1, forward: false);
    }

    private void OnSkipTapped(object? sender, TappedEventArgs e) => DismissTutorial();

    private void DismissTutorial()
    {
        _animCts?.Cancel();
        Preferences.Set("tutorial_shown", true);
        // Mark seen on the backend so tutorial is skipped on all devices
        _ = Task.Run(async () =>
        {
            try
            {
                var userId = await AuthenticationService.Instance.GetUserIdAsync();
                if (userId.HasValue)
                    await new UserApiClient().MarkTutorialSeenAsync(userId.Value);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[TutorialPage] Could not mark tutorial seen on backend: {ex.Message}");
            }
        });
        Navigation.PopModalAsync();
    }

    // ── Per-slide animations ─────────────────────────────────────────────────

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _animCts = new CancellationTokenSource();
        _ = RunSlideAnimationAsync(_animCts.Token);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _animCts?.Cancel();
    }

    private async Task RunSlideAnimationAsync(CancellationToken ct)
    {
        try
        {
            switch (_current)
            {
                case 0: await AnimateWelcomeAsync(ct); break;
                case 1: await AnimateQuickActionsAsync(ct); break;
                case 2: await AnimateAllItemsAsync(ct); break;
                case 3: await AnimateInboxBadgeAsync(ct); break;
                case 4: await AnimateProfileAsync(ct); break;
                case 5: await AnimateTabHighlightAsync(ct); break;
            }
        }
        catch (TaskCanceledException) { }
        catch (OperationCanceledException) { }
    }

    // Slide 0 — Welcome: phones gently float in opposite directions + badge dot breathes + notifications pop in
    private async Task AnimateWelcomeAsync(CancellationToken ct)
    {
        // Fade in notifications sequentially at start
        var notifs = new[] { Notif0, Notif1, Notif2, Notif3 };
        foreach (var n in notifs)
        {
            ct.ThrowIfCancellationRequested();
            await n.FadeTo(1.0, 350, Easing.CubicOut);
            await Task.Delay(150, ct);
        }

        while (!ct.IsCancellationRequested)
        {
            // Badge dot breathes
            await Task.WhenAll(
                BadgeDot.ScaleTo(1.5, 900, Easing.SinInOut),
                BadgeDot.FadeTo(0.35, 900, Easing.SinInOut)
            );
            ct.ThrowIfCancellationRequested();
            await Task.WhenAll(
                BadgeDot.ScaleTo(1.0, 900, Easing.SinInOut),
                BadgeDot.FadeTo(1.0, 900, Easing.SinInOut)
            );
            ct.ThrowIfCancellationRequested();

            // Phones float apart then return
            await Task.WhenAll(
                PhoneMockupLeft.TranslateTo(0, -5, 1000, Easing.SinInOut),
                PhoneMockupRight.TranslateTo(0, 5, 1000, Easing.SinInOut)
            );
            ct.ThrowIfCancellationRequested();
            await Task.WhenAll(
                PhoneMockupLeft.TranslateTo(0, 0, 1000, Easing.SinInOut),
                PhoneMockupRight.TranslateTo(0, 0, 1000, Easing.SinInOut)
            );
            ct.ThrowIfCancellationRequested();

            // Cycle notification visibility — fade one out, fade next back in
            await Notif0.FadeTo(0.4, 600, Easing.SinInOut);
            ct.ThrowIfCancellationRequested();
            await Notif0.FadeTo(1.0, 600, Easing.SinInOut);
            ct.ThrowIfCancellationRequested();

            await Task.Delay(400, ct);
        }
    }

    // Slide 4 — Profile: edit button pulses, phone gently floats
    private async Task AnimateProfileAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            // Edit button pulses to draw attention
            await Task.WhenAll(
                S4EditBtn.ScaleTo(1.3, 700, Easing.SinInOut),
                S4EditBtn.FadeTo(0.65, 700, Easing.SinInOut)
            );
            ct.ThrowIfCancellationRequested();
            await Task.WhenAll(
                S4EditBtn.ScaleTo(1.0, 700, Easing.SinInOut),
                S4EditBtn.FadeTo(1.0, 700, Easing.SinInOut)
            );
            ct.ThrowIfCancellationRequested();

            // Phone gently floats
            await S4ProfilePhone.TranslateTo(0, -4, 900, Easing.SinInOut);
            ct.ThrowIfCancellationRequested();
            await S4ProfilePhone.TranslateTo(0, 0, 900, Easing.SinInOut);
            ct.ThrowIfCancellationRequested();

            await Task.Delay(400, ct);
        }
    }

    // Slide 1 — Templates & AI: template phones float + scan line sweeps + badge dot breathes
    private async Task AnimateQuickActionsAsync(CancellationToken ct)
    {
        // Ensure scan line starts at top of viewfinder
        ScanLine.TranslationY = -55;

        while (!ct.IsCancellationRequested)
        {
            // Add button pulses to draw attention (scale + glow)
            var addPulse = Task.WhenAll(
                S1HomeAddBtn.ScaleTo(1.12, 600, Easing.SinInOut),
                S1HomeAddBtn.FadeTo(0.85, 600, Easing.SinInOut)
            );

            // Template badge dot breathes (golden)
            var dotBreath = Task.WhenAll(
                TemplateBadgeDot.ScaleTo(1.5, 800, Easing.SinInOut),
                TemplateBadgeDot.FadeTo(0.4, 800, Easing.SinInOut)
            );

            // Template phones gently float apart
            var phoneFloat = Task.WhenAll(
                S1PhoneLeft.TranslateTo(0, -4, 900, Easing.SinInOut),
                S1PhoneRight.TranslateTo(0, 4, 900, Easing.SinInOut)
            );

            // Scan line sweeps down viewfinder simultaneously
            var scanDown = ScanLine.TranslateTo(0, 55, 900, Easing.SinInOut);

            await Task.WhenAll(addPulse, dotBreath, phoneFloat, scanDown);
            ct.ThrowIfCancellationRequested();

            // Return — add button, badge dot, phones, and scan line back
            await Task.WhenAll(
                S1HomeAddBtn.ScaleTo(1.0, 600, Easing.SinInOut),
                S1HomeAddBtn.FadeTo(1.0, 600, Easing.SinInOut),
                TemplateBadgeDot.ScaleTo(1.0, 800, Easing.SinInOut),
                TemplateBadgeDot.FadeTo(1.0, 800, Easing.SinInOut),
                S1PhoneLeft.TranslateTo(0, 0, 900, Easing.SinInOut),
                S1PhoneRight.TranslateTo(0, 0, 900, Easing.SinInOut),
                ScanLine.TranslateTo(0, -55, 900, Easing.SinInOut)
            );
            ct.ThrowIfCancellationRequested();

            // Brief pause then AI result phones gently pulse
            await Task.Delay(300, ct);
            await Task.WhenAll(
                S1ScanPhone.ScaleTo(1.03, 300, Easing.CubicOut),
                S1ResultPhone.ScaleTo(1.03, 300, Easing.CubicOut)
            );
            ct.ThrowIfCancellationRequested();
            await Task.WhenAll(
                S1ScanPhone.ScaleTo(1.0, 300, Easing.CubicIn),
                S1ResultPhone.ScaleTo(1.0, 300, Easing.CubicIn)
            );
            ct.ThrowIfCancellationRequested();
            await Task.Delay(400, ct);
        }
    }

    // Slide 2 — FAB: two concentric rings pulse outward
    // Slide 2 — All Items: phone floats, filter chips cycle, FAB pulses, rows highlight
    private async Task AnimateAllItemsAsync(CancellationToken ct)
    {
        var chipBorders = new[] { S2ChipAll, S2ChipActive, S2ChipExpiring, S2ChipExpired };
        var chipLabels  = new[] { S2ChipAllLabel, S2ChipActiveLabel, S2ChipExpiringLabel, S2ChipExpiredLabel };
        var rows        = new[] { S2Row0, S2Row1, S2Row2, S2Row3, S2Row4 };
        int activeChip  = 0;
        int activeRow   = 0;

        while (!ct.IsCancellationRequested)
        {
            // Phone floats up
            var floatUp = S2Phone.TranslateTo(0, -6, 1100, Easing.SinInOut);

            // ⋮ button scale pulse: grow then snap back
            var dotPulse = Task.Run(async () =>
            {
                await S2DotBtn.ScaleTo(1.55, 300, Easing.CubicOut);
                if (!ct.IsCancellationRequested)
                    await S2DotBtn.ScaleTo(1.0, 250, Easing.BounceOut);
            }, ct);

            // FAB pulse ring 1
            S2FabPulse1.Scale   = 1.0;
            S2FabPulse1.Opacity = 0.7;
            var r1 = Task.WhenAll(
                S2FabPulse1.ScaleTo(1.65, 800, Easing.CubicOut),
                S2FabPulse1.FadeTo(0, 800, Easing.CubicOut));
            await Task.Delay(160, ct);
            S2FabPulse2.Scale   = 1.0;
            S2FabPulse2.Opacity = 0.5;
            var r2 = Task.WhenAll(
                S2FabPulse2.ScaleTo(1.65, 800, Easing.CubicOut),
                S2FabPulse2.FadeTo(0, 800, Easing.CubicOut));

            // Highlight a document row
            int prevRow = (activeRow + rows.Length - 1) % rows.Length;
            rows[prevRow].BackgroundColor = Color.FromArgb("#1c1835");
            rows[activeRow].BackgroundColor = Color.FromArgb("#26204e");

            await Task.WhenAll(floatUp, r1, r2);
            ct.ThrowIfCancellationRequested();

            // Phone floats back
            await S2Phone.TranslateTo(0, 0, 1100, Easing.SinInOut);
            ct.ThrowIfCancellationRequested();

            // Cycle active filter chip
            chipBorders[activeChip].BackgroundColor = Color.FromArgb("#1c1835");
            chipLabels[activeChip].TextColor        = Color.FromArgb("#64748b");
            chipLabels[activeChip].FontAttributes   = FontAttributes.None;
            activeChip = (activeChip + 1) % chipBorders.Length;
            chipBorders[activeChip].BackgroundColor = Color.FromArgb("#312e81");
            chipLabels[activeChip].TextColor        = Color.FromArgb("#ffffff");
            chipLabels[activeChip].FontAttributes   = FontAttributes.Bold;

            activeRow = (activeRow + 1) % rows.Length;
            await Task.Delay(500, ct);
        }
    }

    // Slide 3 — Inbox badge: bounces in and out
    private async Task AnimateInboxBadgeAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            await InboxBadge.ScaleTo(1.25, 200, Easing.CubicOut);
            ct.ThrowIfCancellationRequested();
            await InboxBadge.ScaleTo(1.0, 200, Easing.BounceOut);
            ct.ThrowIfCancellationRequested();
            await Task.Delay(1600, ct);
        }
    }

    // Slide 5 — Tab bar: each tab lights up in sequence
    private async Task AnimateTabHighlightAsync(CancellationToken ct)
    {
        var tabs = new[] { TabHighlight0, /* reuse same view, we'll fake it */ TabHighlight0 };
        // We animate the whole tab bar glow label positions via opacity cycling
        var tabViews = new View[] { TabHighlight0 };

        // Cycle through column highlights
        int[] cols = { 0, 1, 2, 3 };
        var labels = new[] { TabLabel0, TabLabel1, TabLabel2, TabLabel3 };
        int active = 0;

        while (!ct.IsCancellationRequested)
        {
            foreach (var lbl in labels)
                lbl.TextColor = Color.FromArgb("#8578a8");

            labels[active].TextColor = Color.FromArgb("#c4b5fd");

            // Pulse TabHighlight0 (it's in column 0 always, just visual)
            await TabHighlight0.ScaleTo(1.15, 200, Easing.CubicOut);
            ct.ThrowIfCancellationRequested();
            await TabHighlight0.ScaleTo(1.0, 200, Easing.CubicIn);
            ct.ThrowIfCancellationRequested();
            await Task.Delay(900, ct);

            active = (active + 1) % 4;
        }
    }
}

