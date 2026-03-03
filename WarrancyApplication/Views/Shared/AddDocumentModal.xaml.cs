using Microsoft.Maui.Controls;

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

    private double _startY;
    private const double SwipeThreshold = 100; // Minimum swipe distance to close

    public AddDocumentModal()
    {
        InitializeComponent();
        
        // Animate modal entrance
        Loaded += OnPageLoaded;
        
        // Add pointer/touch interactions for each card
        SetupInteractiveCards();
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

    private void AddPointerInteraction(Border cardBorder, Border iconBorder)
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

    private async Task AnimateIconEntrance(Border iconBorder, int delay)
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
        await AnimateSelection(CustomBorder, CustomIconBorder);
        
        // Check subscription status before allowing access
        try
        {
            var subscriptionClient = new Services.SubscriptionApiClient();
            var status = await subscriptionClient.GetSubscriptionStatusAsync();
            
            if (status != null && status.Features.CanUseCustomTemplates)
            {
                // User has PRO - allow access to templates
                SelectedType = DocumentTypeSelection.Custom;
                await CloseModalWithAnimation();
            }
            else
            {
                // User is on Free tier - show upgrade prompt
                await CloseModalWithAnimation();
                await Task.Delay(300); // Wait for modal to close
                
                var upgrade = await Application.Current!.MainPage!.DisplayAlert(
                    "?? Premium Feature",
                    "Custom Templates are a PRO feature.\n\nUpgrade to PRO to:\n• Create unlimited custom templates\n• Design your own document types\n• Add custom fields and validation\n\nWould you like to test PRO features now?",
                    "Go to Test Panel",
                    "Maybe Later");
                
                if (upgrade)
                {
                    // Navigate to subscription test page using NavigationPage
                    if (Application.Current?.MainPage is NavigationPage navPage)
                    {
                        await navPage.Navigation.PushAsync(new Views.Settings.SubscriptionTestPage());
                    }
                    else if (Application.Current?.MainPage is TabbedPage tabbedPage && tabbedPage.CurrentPage is NavigationPage currentNav)
                    {
                        await currentNav.Navigation.PushAsync(new Views.Settings.SubscriptionTestPage());
                    }
                }
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AddDocumentModal] Error checking subscription: {ex.Message}");
            // On error, still show the feature but with warning
            await CloseModalWithAnimation();
            await Task.Delay(300);
            
            await Application.Current!.MainPage!.DisplayAlert(
                "Connection Error",
                "Could not verify subscription status. This feature requires PRO membership.",
                "OK");
        }
    }

    private async void OnBackgroundTapped(object sender, TappedEventArgs e)
    {
        SelectedType = DocumentTypeSelection.None;
        await CloseModalWithAnimation();
    }

    private async Task AnimateSelection(Border? cardBorder, Border? iconBorder)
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
