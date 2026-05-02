using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Templates;

public partial class TemplateActionModal : ContentPage
{
    public enum TemplateAction { None, Edit, Duplicate, CreateDocument, Delete }

    public TemplateAction SelectedAction { get; private set; } = TemplateAction.None;

    private readonly LocalizationService _loc = LocalizationService.Instance;

    public TemplateActionModal(string templateName)
    {
        InitializeComponent();
        TemplateTitleLabel.Text = templateName;
        ApplyLocalization();
        Loaded += OnPageLoaded;
    }

    private void ApplyLocalization()
    {
        EditLabel.Text      = _loc["Template_EditTemplate"];
        DuplicateLabel.Text = _loc["Template_Duplicate"];
        CreateDocLabel.Text = _loc["Template_CreateDocument"];
        DeleteLabel.Text    = _loc["Template_Delete"];
        CancelLabel.Text    = _loc["Template_Cancel"];
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        if (DialogBorder == null) return;
        DialogBorder.Opacity = 0;
        DialogBorder.Scale = 0.88;
        await Task.WhenAll(
            DialogBorder.FadeTo(1, 260, Easing.CubicIn),
            DialogBorder.ScaleTo(1.0, 300, Easing.SpringOut)
        );
    }

    private async void OnEditTapped(object sender, TappedEventArgs e)
    {
        SelectedAction = TemplateAction.Edit;
        await CloseWithAnimation();
    }

    private async void OnDuplicateTapped(object sender, TappedEventArgs e)
    {
        SelectedAction = TemplateAction.Duplicate;
        await CloseWithAnimation();
    }

    private async void OnCreateDocTapped(object sender, TappedEventArgs e)
    {
        SelectedAction = TemplateAction.CreateDocument;
        await CloseWithAnimation();
    }

    private async void OnDeleteTapped(object sender, TappedEventArgs e)
    {
        SelectedAction = TemplateAction.Delete;
        await CloseWithAnimation();
    }

    private async void OnCancelTapped(object sender, TappedEventArgs e)
    {
        SelectedAction = TemplateAction.None;
        await CloseWithAnimation();
    }

    private async void OnBackgroundTapped(object sender, TappedEventArgs e)
    {
        SelectedAction = TemplateAction.None;
        await CloseWithAnimation();
    }

    private async Task CloseWithAnimation()
    {
        if (DialogBorder != null)
        {
            await Task.WhenAll(
                DialogBorder.FadeTo(0, 220, Easing.CubicIn),
                DialogBorder.ScaleTo(0.88, 220, Easing.CubicIn)
            );
        }
        await Navigation.PopModalAsync(false);
    }
}
