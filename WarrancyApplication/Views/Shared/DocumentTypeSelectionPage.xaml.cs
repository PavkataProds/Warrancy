using WarrancyApplication.Views.Add;
using WarrancyApplication.Models;

namespace WarrancyApplication.Views.Shared;

public partial class DocumentTypeSelectionPage : ContentPage
{
    private readonly Func<Task> _onDocumentAdded;

    public DocumentTypeSelectionPage(Func<Task> onDocumentAdded)
    {
        InitializeComponent();
        _onDocumentAdded = onDocumentAdded;
    }

    private async void OnWarrantyTapped(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AddWarrantyPage(async warranty =>
        {
            try
            {
                var success = await WarrantyRepository.AddWarrantyAsync(warranty);
                if (success)
                {
                    await _onDocumentAdded();
                    await Navigation.PopToRootAsync(); // Go back to main page
                }
                return success;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error adding warranty: {ex.Message}");
                await DisplayAlert("Error", "Failed to add warranty. Please try again.", "OK");
                return false;
            }
        }));
    }

    private async void OnContractTapped(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AddContractPage(async contract =>
        {
            try
            {
                var success = await ContractRepository.AddContractAsync(contract);
                if (success)
                {
                    await _onDocumentAdded();
                    await Navigation.PopToRootAsync(); // Go back to main page
                }
                return success;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error adding contract: {ex.Message}");
                await DisplayAlert("Error", "Failed to add contract. Please try again.", "OK");
                return false;
            }
        }));
    }

    private async void OnInvoiceTapped(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AddInvoicePage(async invoice =>
        {
            try
            {
                var success = await InvoiceRepository.AddInvoiceAsync(invoice);
                if (success)
                {
                    await _onDocumentAdded();
                    await Navigation.PopToRootAsync(); // Go back to main page
                }
                return success;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error adding invoice: {ex.Message}");
                await DisplayAlert("Error", "Failed to add invoice. Please try again.", "OK");
                return false;
            }
        }));
    }

    private async void OnCertificateTapped(object sender, EventArgs e)
    {
        await Navigation.PushAsync(new AddCertificatePage(async certificate =>
        {
            try
            {
                var success = await CertificateRepository.AddCertificateAsync(certificate);
                if (success)
                {
                    await _onDocumentAdded();
                    await Navigation.PopToRootAsync(); // Go back to main page
                }
                return success;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error adding certificate: {ex.Message}");
                await DisplayAlert("Error", "Failed to add certificate. Please try again.", "OK");
                return false;
            }
        }));
    }

    private async void OnCancelClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }
}