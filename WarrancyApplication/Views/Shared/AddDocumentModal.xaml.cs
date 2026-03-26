using Microsoft.Maui.Controls;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Shared;

public partial class AddDocumentModal : ContentPage
{
    public enum DocumentTypeSelection
    {
        None,
        Warranty,
        Contract,
        Invoice,
        Certificate,
        File,
        Custom
    }

    public DocumentTypeSelection SelectedType { get; private set; } = DocumentTypeSelection.None;

    private readonly SubscriptionApiClient _subscriptionClient = new();

    private double _startY;
    private const double SwipeThreshold = 100; // Minimum swipe distance to close

    public AddDocumentModal()
    {
        InitializeComponent();
        
        // Animate modal entrance
        Loaded += OnPageLoaded;
        
        // Add pointer/touch interactions for each card
        SetupInteractiveCards();

        var loc = LocalizationService.Instance;
        ModalTitleLabel.Text = loc["AddType_Title"];
        ModalSubtitleLabel.Text = loc["AddType_Subtitle"];
        WarrantyLabel.Text = loc["AddType_Warranty"];
        WarrantySubLabel.Text = loc["AddType_WarrantySub"];
        ContractLabel.Text = loc["AddType_Contract"];
        ContractSubLabel.Text = loc["AddType_ContractSub"];
        InvoiceLabel.Text = loc["AddType_Invoice"];
        InvoiceSubLabel.Text = loc["AddType_InvoiceSub"];
        CertificateLabel.Text = loc["AddType_Certificate"];
        CertificateSubLabel.Text = loc["AddType_CertificateSub"];
        FileLabel.Text = loc["AddType_File"];
        FileSubLabel.Text = loc["AddType_FileSub"];
        CustomLabel.Text = loc["AddType_Custom"];
        CustomSubLabel.Text = loc["AddType_CustomSub"];
    }

    private void SetupInteractiveCards()
    {
        // Add hover effects using pointer gesture recognizers
        AddPointerInteraction(WarrantyBorder, WarrantyIconBorder);
        AddPointerInteraction(ContractBorder, ContractIconBorder);
        AddPointerInteraction(InvoiceBorder, InvoiceIconBorder);
        AddPointerInteraction(CertificateBorder, CertificateIconBorder);
        AddPointerInteraction(FileBorder, FileIconBorder);
        AddPointerInteraction(CustomBorder, CustomIconBorder);
    }

    private void AddPointerInteraction(Border cardBorder, View iconBorder)
    {
        var pointerGesture = new PointerGestureRecognizer();
        
        pointerGesture.PointerEntered += (s, e) =>
        {
            // Animate on hover/press
            _ = Task.WhenAll(
                cardBorder.ScaleTo(1.05, 150, Easing.CubicOut),
                iconBorder.RotateTo(10, 150, Easing.SpringOut)
            );
        };
        
        pointerGesture.PointerExited += (s, e) =>
        {
            // Return to normal
            _ = Task.WhenAll(
                cardBorder.ScaleTo(1.0, 150, Easing.CubicOut),
                iconBorder.RotateTo(0, 150, Easing.SpringOut)
            );
        };
        
        pointerGesture.PointerPressed += (s, e) =>
        {
            // Press feedback
            _ = Task.WhenAll(
                cardBorder.ScaleTo(0.95, 100, Easing.CubicOut),
                iconBorder.ScaleTo(0.9, 100, Easing.CubicOut)
            );
        };
        
        pointerGesture.PointerReleased += (s, e) =>
        {
            // Release animation
            _ = Task.WhenAll(
                cardBorder.ScaleTo(1.0, 100, Easing.SpringOut),
                iconBorder.ScaleTo(1.0, 100, Easing.SpringOut)
            );
        };
        
        cardBorder.GestureRecognizers.Add(pointerGesture);
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        // Start modal off-screen at bottom
        if (ModalBorder != null)
        {
            ModalBorder.TranslationY = 600;
            ModalBorder.Opacity = 0;
            
            // Slide up with fade in
            await Task.WhenAll(
                ModalBorder.TranslateTo(0, 0, 350, Easing.CubicOut),
                ModalBorder.FadeTo(1, 300, Easing.CubicIn)
            );
            
            // Stagger icon entrance animations
            await Task.Delay(100);
            await AnimateIconEntrance(WarrantyIconBorder, 0);
            await AnimateIconEntrance(ContractIconBorder, 50);
            await AnimateIconEntrance(InvoiceIconBorder, 50);
            await AnimateIconEntrance(CertificateIconBorder, 50);
            await AnimateIconEntrance(FileIconBorder, 50);
            await AnimateIconEntrance(CustomIconBorder, 50);
        }
    }

    private async Task AnimateIconEntrance(View iconBorder, int delay)
    {
        if (iconBorder == null) return;
        
        iconBorder.Scale = 0;
        iconBorder.Rotation = -180;
        
        await Task.Delay(delay);
        
        await Task.WhenAll(
            iconBorder.ScaleTo(1.0, 400, Easing.SpringOut),
            iconBorder.RotateTo(0, 400, Easing.SpringOut)
        );
    }

    private void OnPanUpdated(object? sender, PanUpdatedEventArgs e)
    {
        if (ModalBorder == null) return;

        switch (e.StatusType)
        {
            case GestureStatus.Started:
                _startY = ModalBorder.TranslationY;
                break;

            case GestureStatus.Running:
                // Only allow downward swipes
                var newY = _startY + e.TotalY;
                if (newY > 0)
                {
                    ModalBorder.TranslationY = newY;
                    
                    // Fade out as user swipes down
                    var opacity = 1 - (newY / 600);
                    ModalBorder.Opacity = Math.Max(0.3, opacity);
                }
                break;

            case GestureStatus.Completed:
                // If swiped down enough, close the modal
                if (ModalBorder.TranslationY > SwipeThreshold)
                {
                    SelectedType = DocumentTypeSelection.None;
                    _ = CloseModalWithAnimation();
                }
                else
                {
                    // Snap back to original position
                    _ = Task.WhenAll(
                        ModalBorder.TranslateTo(0, 0, 200, Easing.SpringOut),
                        ModalBorder.FadeTo(1, 200)
                    );
                }
                break;

            case GestureStatus.Canceled:
                // Snap back to original position
                _ = Task.WhenAll(
                    ModalBorder.TranslateTo(0, 0, 200, Easing.SpringOut),
                    ModalBorder.FadeTo(1, 200)
                );
                break;
        }
    }

    private async void OnWarrantyTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection(WarrantyBorder, WarrantyIconBorder);
        SelectedType = DocumentTypeSelection.Warranty;
        await CloseModalWithAnimation();
    }

    private async void OnContractTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection(ContractBorder, ContractIconBorder);
        SelectedType = DocumentTypeSelection.Contract;
        await CloseModalWithAnimation();
    }

    private async void OnInvoiceTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection(InvoiceBorder, InvoiceIconBorder);
        SelectedType = DocumentTypeSelection.Invoice;
        await CloseModalWithAnimation();
    }

    private async void OnCertificateTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection(CertificateBorder, CertificateIconBorder);
        SelectedType = DocumentTypeSelection.Certificate;
        await CloseModalWithAnimation();
    }

    private async void OnFileTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection(FileBorder, FileIconBorder);
        SelectedType = DocumentTypeSelection.File;
        await CloseModalWithAnimation();
    }

    private async void OnCustomTapped(object sender, TappedEventArgs e)
    {
        // --- Premium gate ---
        var subscription = await _subscriptionClient.GetSubscriptionStatusAsync();
        bool canUseCustomTemplates = subscription?.Features?.CanUseCustomTemplates == true;

        if (!canUseCustomTemplates)
        {
            var loc = LocalizationService.Instance;
            await DisplayAlert(
                loc["Premium_Feature"],
                loc["Premium_TemplateMsg"],
                loc["Alert_OK"]);
            return;
        }
        // --------------------

        await AnimateSelection(CustomBorder, CustomIconBorder);
        SelectedType = DocumentTypeSelection.Custom;
        await CloseModalWithAnimation();
        // Navigation to TemplateListPage is handled by the calling page after the modal closes
    }


    private async void OnBackgroundTapped(object sender, TappedEventArgs e)
    {
        SelectedType = DocumentTypeSelection.None;
        await CloseModalWithAnimation();
    }

    private async Task AnimateSelection(Border? cardBorder, View? iconBorder)
    {
        if (cardBorder == null || iconBorder == null) return;

        // Enhanced selection animation - pulse and glow
        await Task.WhenAll(
            cardBorder.ScaleTo(0.92, 80, Easing.CubicOut),
            iconBorder.ScaleTo(1.2, 80, Easing.CubicOut),
            iconBorder.RotateTo(360, 300, Easing.CubicOut)
        );
        
        await Task.WhenAll(
            cardBorder.ScaleTo(1.0, 80, Easing.CubicOut),
            iconBorder.ScaleTo(1.0, 80, Easing.CubicOut)
        );
    }

    private async Task CloseModalWithAnimation()
    {
        // Slide down and fade out
        if (ModalBorder != null)
        {
            await Task.WhenAll(
                ModalBorder.TranslateTo(0, 600, 300, Easing.CubicIn),
                ModalBorder.FadeTo(0, 250, Easing.CubicIn)
            );
        }
        
        await Navigation.PopModalAsync(false); // false to skip default animation
    }
}
