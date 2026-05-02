using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using Microsoft.Maui.Controls;
using WarrancyApplication.Helpers;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Services;
using WarrancyApplication.Views.Add;

namespace WarrancyApplication.Views.Templates;

public partial class TemplateListPage : ContentPage
{
    private ObservableCollection<DocumentTemplate> _allTemplates = new();
    private ObservableCollection<DocumentTemplate> _filteredTemplates = new();
    private bool _isRefreshing;
    private bool _hasLoadedOnce;
    private readonly LocalizationService _loc = LocalizationService.Instance;
    public ObservableCollection<DocumentTemplate> FilteredTemplates => _filteredTemplates;
    
    public bool IsRefreshing
    {
        get => _isRefreshing;
        set
        {
            _isRefreshing = value;
            OnPropertyChanged();
        }
    }

    public TemplateListPage()
    {
        InitializeComponent();
        BindingContext = this;
        
        _loc.LanguageChanged += ApplyLocalization;
        ApplyLocalization();
        
        // Subscribe to template repository changes
        TemplateRepository.Templates.CollectionChanged += OnTemplatesCollectionChanged;
    }

    private void ApplyLocalization()
    {
        TitleLabel.Text = _loc["Template_Title"];
        SubtitleLabel.Text = _loc["Template_SubtitleDefault"];
        SearchEntry.Placeholder = _loc["Template_Search"];
        NoTemplatesTitleLabel.Text = _loc["Template_NoTemplates"];
        NoTemplatesSubLabel.Text = _loc["Template_NoTemplatesSub"];
        PremiumBadgeLabel.Text = _loc["Template_PremiumBadge"];
        // Refresh bindings to update FieldCountText for current language
        TemplatesCollectionView.ItemsSource = null;
        TemplatesCollectionView.ItemsSource = FilteredTemplates;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        
        if (!_hasLoadedOnce)
        {
            Debug.WriteLine("[TemplateListPage] OnAppearing - Initial load");
            _hasLoadedOnce = true;
            await LoadTemplatesAsync();
        }
        else
        {
            Debug.WriteLine("[TemplateListPage] OnAppearing - Already loaded, refreshing filtered list only");
            RefreshFilteredTemplates();
        }
        
        // Start pulsing animation
        StartPulsingAnimation();
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        // Stop animations
        CreateButtonPulseRing.AbortAnimation("PulseAnimation");
    }

    private void OnTemplatesCollectionChanged(object? sender, System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
    {
        Debug.WriteLine("[TemplateListPage] Templates collection changed, refreshing list");
        RefreshFilteredTemplates();
    }

    private async Task LoadTemplatesAsync()
    {
        try
        {
            IsRefreshing = true;
            Debug.WriteLine("[TemplateListPage] Loading templates...");
            
            var authService = Services.AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            
            if (userId.HasValue)
            {
                await TemplateRepository.LoadUserTemplatesAsync(userId.Value);
                _allTemplates = new ObservableCollection<DocumentTemplate>(TemplateRepository.Templates);
                RefreshFilteredTemplates();
                
                Debug.WriteLine($"[TemplateListPage] Loaded {_allTemplates.Count} templates");
                
                // Update subtitle
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    if (SubtitleLabel != null)
                    {
                        SubtitleLabel.Text = _allTemplates.Count == 0
                            ? _loc["Template_FirstCreate"]
                            : _allTemplates.Count == 1 ? _loc["Template_CountSingle"] : _loc.Get("Template_Count", _allTemplates.Count);
                    }
                });
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateListPage] Error loading templates: {ex.Message}");
            await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc["Template_LoadError"], _loc["Alert_OK"]);
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private void RefreshFilteredTemplates()
    {
        var searchText = SearchEntry.Text?.ToLower() ?? string.Empty;
        
        var filtered = string.IsNullOrWhiteSpace(searchText)
            ? _allTemplates.ToList()
            : _allTemplates.Where(t => 
                t.Name.ToLower().Contains(searchText) || 
                (t.Description?.ToLower().Contains(searchText) ?? false))
              .ToList();
        
        _filteredTemplates.Clear();
        foreach (var template in filtered.OrderByDescending(t => t.UpdatedAt))
        {
            _filteredTemplates.Add(template);
        }
        
        OnPropertyChanged(nameof(FilteredTemplates));
    }

    private async void OnRefreshing(object sender, EventArgs e)
    {
        await LoadTemplatesAsync();
        RefreshView.IsRefreshing = false;
    }

    private void OnSearchTextChanged(object sender, TextChangedEventArgs e)
    {
        RefreshFilteredTemplates();
    }

    private async void OnBackClicked(object sender, EventArgs e)
    {
        await Navigation.PopAsync();
    }



    private async void OnCreateTemplateClicked(object sender, EventArgs e)
    {
        Debug.WriteLine("[TemplateListPage] Create template button clicked");
        
        // Animate button press
        await AnimateButtonPress(CreateButton);
        
        // Navigate to template builder
        await Navigation.PushAsync(new TemplateBuilderPage());
    }

    private async void OnTemplateSelected(object sender, EventArgs e)
    {
        if (sender is Border border && border.BindingContext is DocumentTemplate template)
        {
            Debug.WriteLine($"[TemplateListPage] Template selected: {template.Name}");
            
            // Animate selection
            await border.ScaleTo(0.95, 50);
            await border.ScaleTo(1.0, 50);
            
            // Navigate to create document from template
            await Navigation.PushAsync(new AddTemplatedDocumentPage(template, async (doc) =>
            {
                var success = await TemplatedDocumentRepository.AddTemplatedDocumentAsync(doc);
                return success;
            }));
        }
    }

    private async void OnTemplateMenuTapped(object sender, EventArgs e)
    {
        if (sender is Border border && border.BindingContext is DocumentTemplate template)
        {
            Debug.WriteLine($"[TemplateListPage] Menu tapped for template: {template.Name}");

#if ANDROID
            var modal = new TemplateActionModal(template.Name);
            await Navigation.PushModalAsync(modal, false);
            while (Navigation.ModalStack.Contains(modal))
                await Task.Delay(50);
            var selectedAction = modal.SelectedAction;
#else
            var action = await this.ShowStyledActionSheetAsync(template.Name, _loc["Template_Cancel"],
                _loc["Template_EditTemplate"], _loc["Template_Duplicate"],
                _loc["Template_CreateDocument"], _loc["Template_Delete"]);
            var selectedAction = action == _loc["Template_EditTemplate"]   ? TemplateActionModal.TemplateAction.Edit
                               : action == _loc["Template_Duplicate"]      ? TemplateActionModal.TemplateAction.Duplicate
                               : action == _loc["Template_CreateDocument"] ? TemplateActionModal.TemplateAction.CreateDocument
                               : action == _loc["Template_Delete"]         ? TemplateActionModal.TemplateAction.Delete
                               : TemplateActionModal.TemplateAction.None;
#endif

            if (selectedAction == TemplateActionModal.TemplateAction.Edit)
            {
                try { await Navigation.PushAsync(new TemplateBuilderPage(template.Id)); }
                catch (Exception ex) { await this.ShowStyledAlertAsync(_loc["Alert_Error"], ex.Message, _loc["Alert_OK"]); }
            }
            else if (selectedAction == TemplateActionModal.TemplateAction.Duplicate)
            {
                try
                {
                    var authService = Services.AuthenticationService.Instance;
                    var userId = await authService.GetUserIdAsync();
                    if (userId.HasValue) await DuplicateTemplateAsync(template, userId.Value);
                }
                catch (Exception ex) { await this.ShowStyledAlertAsync(_loc["Alert_Error"], ex.Message, _loc["Alert_OK"]); }
            }
            else if (selectedAction == TemplateActionModal.TemplateAction.CreateDocument)
            {
                try
                {
                    await Navigation.PushAsync(new AddTemplatedDocumentPage(template, async (doc) =>
                    {
                        var success = await TemplatedDocumentRepository.AddTemplatedDocumentAsync(doc);
                        return success;
                    }));
                }
                catch (Exception ex) { await this.ShowStyledAlertAsync(_loc["Alert_Error"], ex.Message, _loc["Alert_OK"]); }
            }
            else if (selectedAction == TemplateActionModal.TemplateAction.Delete)
            {
                try
                {
                    var authService = Services.AuthenticationService.Instance;
                    var userId = await authService.GetUserIdAsync();
                    if (userId.HasValue) await DeleteTemplateAsync(template, userId.Value);
                }
                catch (Exception ex) { await this.ShowStyledAlertAsync(_loc["Alert_Error"], ex.Message, _loc["Alert_OK"]); }
            }
        }
    }

    private async Task DuplicateTemplateAsync(DocumentTemplate template, Guid userId)
    {
        try
        {
            IsRefreshing = true;
            Debug.WriteLine($"[TemplateListPage] Duplicating template: {template.Name}");
            
            var duplicated = await TemplateRepository.DuplicateTemplateAsync(template.Id, userId);
            
            if (duplicated != null)
            {
                Debug.WriteLine($"[TemplateListPage] Template duplicated successfully: {duplicated.Name}");
#if ANDROID
                var alertModal = new TemplateAlertModal(_loc["Alert_Success"], _loc.Get("Template_DuplicateSuccess", template.Name), _loc["Alert_OK"]);
                await Navigation.PushModalAsync(alertModal, false);
                while (Navigation.ModalStack.Contains(alertModal))
                    await Task.Delay(50);
#else
                await this.ShowStyledAlertAsync(_loc["Alert_Success"], _loc.Get("Template_DuplicateSuccess", template.Name), _loc["Alert_OK"]);
#endif
                await LoadTemplatesAsync();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateListPage] Error duplicating template: {ex.Message}");
            await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc.Get("Template_DuplicateError", ex.Message), _loc["Alert_OK"]);
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task DeleteTemplateAsync(DocumentTemplate template, Guid userId)
    {
#if ANDROID
        var modal = new TemplateConfirmModal(
            _loc["Template_DeleteTitle"],
            _loc.Get("Template_DeleteConfirmMsg", template.Name),
            _loc["Alert_Delete"],
            _loc["Alert_Cancel"]);
        await Navigation.PushModalAsync(modal, false);
        while (Navigation.ModalStack.Contains(modal))
            await Task.Delay(50);
        if (!modal.WasConfirmed) return;
#else
        var confirm = await this.ShowStyledConfirmAsync(
            _loc["Template_DeleteTitle"],
            _loc.Get("Template_DeleteConfirmMsg", template.Name),
            _loc["Alert_Delete"],
            _loc["Alert_Cancel"],
            isDangerous: true);
        if (!confirm) return;
#endif

        try
        {
            IsRefreshing = true;
            Debug.WriteLine($"[TemplateListPage] Deleting template: {template.Name}");
            
            var success = await TemplateRepository.DeleteTemplateAsync(template.Id, userId);
            
            if (success)
            {
                Debug.WriteLine($"[TemplateListPage] Template deleted successfully");
#if ANDROID
                var alertModal = new TemplateAlertModal(_loc["Alert_Success"], _loc["Template_DeletedSuccess"], _loc["Alert_OK"]);
                await Navigation.PushModalAsync(alertModal, false);
                while (Navigation.ModalStack.Contains(alertModal))
                    await Task.Delay(50);
#else
                await this.ShowStyledAlertAsync(_loc["Alert_Success"], _loc["Template_DeletedSuccess"], _loc["Alert_OK"]);
#endif
                await LoadTemplatesAsync();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateListPage] Error deleting template: {ex.Message}");
            await this.ShowStyledAlertAsync(_loc["Alert_Error"], _loc.Get("Template_DeleteError", ex.Message), _loc["Alert_OK"]);
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task AnimateButtonPress(View button)
    {
        await button.ScaleTo(0.9, 50);
        await button.ScaleTo(1.0, 50);
    }

    private void StartPulsingAnimation()
    {
        var animation = new Animation(v => CreateButtonPulseRing.Scale = v, 1.0, 1.15);
        animation.Commit(
            this,
            "PulseAnimation",
            16,
            1500,
            Easing.SinInOut,
            (v, c) => CreateButtonPulseRing.Scale = 1.0,
            () => true);
    }
}
