using System.ComponentModel;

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
        
        // Animate modal entrance
        Loaded += OnPageLoaded;
    }

    private async void OnPageLoaded(object? sender, EventArgs e)
    {
        // Start modal off-screen (below)
        if (MenuBorder != null)
        {
            MenuBorder.TranslationY = 400;
            MenuBorder.Opacity = 0;
            MenuBorder.Scale = 0.9;
            
            // Slide up with fade in and scale
            await Task.WhenAll(
                MenuBorder.TranslateTo(0, 0, 350, Easing.CubicOut),
                MenuBorder.FadeTo(1, 300, Easing.CubicIn),
                MenuBorder.ScaleTo(1.0, 350, Easing.SpringOut)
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

        // Press feedback - scale down then back up
        await button.ScaleTo(0.95, 100, Easing.CubicOut);
        await button.ScaleTo(1.0, 100, Easing.SpringOut);
    }

    private async Task CloseModalWithAnimation()
    {
        // Slide down and fade out with scale
        if (MenuBorder != null)
        {
            await Task.WhenAll(
                MenuBorder.TranslateTo(0, 400, 300, Easing.CubicIn),
                MenuBorder.FadeTo(0, 250, Easing.CubicIn),
                MenuBorder.ScaleTo(0.9, 300, Easing.CubicIn)
            );
        }
        
        await Navigation.PopModalAsync(false); // false to skip default animation
    }

    public new event PropertyChangedEventHandler? PropertyChanged;

    protected new void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
