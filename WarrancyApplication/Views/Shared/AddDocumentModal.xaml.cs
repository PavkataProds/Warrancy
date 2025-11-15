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
        Certificate
    }

    public DocumentTypeSelection SelectedType { get; private set; } = DocumentTypeSelection.None;

    public AddDocumentModal()
    {
        InitializeComponent();
        
        // Animate modal entrance
        Loaded += OnPageLoaded;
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
        }
    }

    private async void OnWarrantyTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection(sender as Border);
        SelectedType = DocumentTypeSelection.Warranty;
        await CloseModalWithAnimation();
    }

    private async void OnContractTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection(sender as Border);
        SelectedType = DocumentTypeSelection.Contract;
        await CloseModalWithAnimation();
    }

    private async void OnInvoiceTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection(sender as Border);
        SelectedType = DocumentTypeSelection.Invoice;
        await CloseModalWithAnimation();
    }

    private async void OnCertificateTapped(object sender, TappedEventArgs e)
    {
        await AnimateSelection(sender as Border);
        SelectedType = DocumentTypeSelection.Certificate;
        await CloseModalWithAnimation();
    }

    private async void OnCancelTapped(object sender, TappedEventArgs e)
    {
        SelectedType = DocumentTypeSelection.None;
        await CloseModalWithAnimation();
    }

    private async void OnBackgroundTapped(object sender, TappedEventArgs e)
    {
        SelectedType = DocumentTypeSelection.None;
        await CloseModalWithAnimation();
    }

    private async Task AnimateSelection(Border? border)
    {
        if (border == null) return;

        // Enhanced selection animation - scale and glow
        await Task.WhenAll(
            border.ScaleTo(0.92, 80, Easing.CubicOut),
            border.FadeTo(0.7, 80)
        );
        
        await Task.WhenAll(
            border.ScaleTo(1.0, 80, Easing.CubicOut),
            border.FadeTo(1.0, 80)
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
