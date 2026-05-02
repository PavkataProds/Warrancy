using System.ComponentModel;
using WarrancyApplication.Services;

namespace WarrancyApplication.Views.Shared;

public partial class DocumentContextMenuModal : ContentPage, INotifyPropertyChanged
{
    public enum MenuAction
    {
        None,
        Edit,
        Delete
    }

    public MenuAction SelectedAction { get; private set; } = MenuAction.None;

    private readonly TaskCompletionSource<MenuAction> _actionTcs = new(TaskCreationOptions.RunContinuationsAsynchronously);

    /// <summary>
    /// Awaitable task that completes with the selected action once the modal has fully closed.
    /// </summary>
    public Task<MenuAction> ActionTask => _actionTcs.Task;

    private string _documentTitle = "";
    public string DocumentTitle
    {
        get => _documentTitle;
        set
        {
            _documentTitle = value;
            OnPropertyChanged(nameof(DocumentTitle));
        }
    }

    private string _documentType = "";
    public string DocumentType
    {
        get => _documentType;
        set
        {
            _documentType = value;
            OnPropertyChanged(nameof(DocumentType));
        }
    }

    public DocumentContextMenuModal(string documentTitle, string documentType)
    {
        InitializeComponent();

        DocumentTitle = documentTitle;
        DocumentType = documentType;

        BindingContext = this;

        var loc = LocalizationService.Instance;
        EditLabel.Text   = loc["Menu_EditDocument"];
        DeleteLabel.Text = loc["Menu_DeleteDocument"];
        CancelLabel.Text = loc["Menu_Cancel"];

        Loaded += OnPageLoaded;
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        if (MenuBorder != null)
        {
            MenuBorder.Opacity = 0;
            MenuBorder.Scale = 0.88;

            await Task.WhenAll(
                MenuBorder.FadeTo(1, 260, Easing.CubicIn),
                MenuBorder.ScaleTo(1.0, 300, Easing.SpringOut)
            );
        }
    }

    private async void OnEditTapped(object sender, TappedEventArgs e)
    {
        await AnimateButtonPress(EditButton);
        SelectedAction = MenuAction.Edit;
        await CloseModalWithAnimation();
    }

    private async void OnDeleteTapped(object sender, TappedEventArgs e)
    {
        await AnimateButtonPress(DeleteButton);
        SelectedAction = MenuAction.Delete;
        await CloseModalWithAnimation();
    }

    private async void OnCancelTapped(object sender, TappedEventArgs e)
    {
        await AnimateButtonPress(CancelButton);
        SelectedAction = MenuAction.None;
        await CloseModalWithAnimation();
    }

    private async void OnBackgroundTapped(object sender, TappedEventArgs e)
    {
        SelectedAction = MenuAction.None;
        await CloseModalWithAnimation();
    }

    private async Task AnimateButtonPress(Border? button)
    {
        if (button == null) return;

        await button.ScaleTo(0.95, 100, Easing.CubicOut);
        await button.ScaleTo(1.0, 100, Easing.SpringOut);
    }

    private async Task CloseModalWithAnimation()
    {
        if (MenuBorder != null)
        {
            await Task.WhenAll(
                MenuBorder.FadeTo(0, 220, Easing.CubicIn),
                MenuBorder.ScaleTo(0.88, 220, Easing.CubicIn)
            );
        }

        await Navigation.PopModalAsync(false);

        // Signal after the pop is fully complete so callers get the correct SelectedAction
        _actionTcs.TrySetResult(SelectedAction);
    }

    public new event PropertyChangedEventHandler? PropertyChanged;

    protected new void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
