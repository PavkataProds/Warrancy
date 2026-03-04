using System;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Linq;
using Microsoft.Maui.Controls;
using WarrancyApplication.Models;
using WarrancyApplication.Models.Types;
using WarrancyApplication.Views.Add;

namespace WarrancyApplication.Views.Templates;

public partial class TemplateListPage : ContentPage
{
    private ObservableCollection<DocumentTemplate> _allTemplates = new();
    private ObservableCollection<DocumentTemplate> _filteredTemplates = new();
    private bool _isRefreshing;
    private bool _hasLoadedOnce;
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
        
        // Subscribe to template repository changes
        TemplateRepository.Templates.CollectionChanged += OnTemplatesCollectionChanged;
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
                            ? "Create your first custom template" 
                            : $"{_allTemplates.Count} template{(_allTemplates.Count == 1 ? "" : "s")}";
                    }
                });
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateListPage] Error loading templates: {ex.Message}");
            await DisplayAlert("Error", "Failed to load templates. Please try again.", "OK");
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

    private DocumentTemplate? _menuTemplate;

    private async void OnTemplateMenuTapped(object sender, EventArgs e)
    {
        if (sender is Border border && border.BindingContext is DocumentTemplate template)
        {
            Debug.WriteLine($"[TemplateListPage] Menu tapped for template: {template.Name}");
            _menuTemplate = template;
            
            // Set title
            MenuTitleLabel.Text = template.Name;
            MenuSubtitleLabel.Text = "Choose an action";
            
            // Show overlay with animation
            MenuOverlay.IsVisible = true;
            MenuOverlay.Opacity = 0;
            MenuCard.Opacity = 0;
            MenuCard.TranslationY = 40;
            
            await Task.WhenAll(
                MenuOverlay.FadeTo(1, 200, Easing.CubicOut),
                MenuCard.FadeTo(1, 250, Easing.CubicOut),
                MenuCard.TranslateTo(0, 0, 250, Easing.CubicOut)
            );
        }
    }

    private async Task HideMenuOverlay()
    {
        await Task.WhenAll(
            MenuOverlay.FadeTo(0, 150, Easing.CubicIn),
            MenuCard.FadeTo(0, 150, Easing.CubicIn),
            MenuCard.TranslateTo(0, 20, 150, Easing.CubicIn)
        );
        MenuOverlay.IsVisible = false;
        _menuTemplate = null;
    }

    private async void OnMenuOverlayDismiss(object sender, EventArgs e)
    {
        await HideMenuOverlay();
    }

    private async void OnMenuEditTapped(object sender, EventArgs e)
    {
        var template = _menuTemplate;
        await HideMenuOverlay();
        if (template == null) return;
        
        try
        {
            await Navigation.PushAsync(new TemplateBuilderPage(template.Id));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateListPage] Error editing template: {ex.Message}");
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnMenuDuplicateTapped(object sender, EventArgs e)
    {
        var template = _menuTemplate;
        await HideMenuOverlay();
        if (template == null) return;
        
        try
        {
            var authService = Services.AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            if (!userId.HasValue) return;
            await DuplicateTemplateAsync(template, userId.Value);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateListPage] Error duplicating template: {ex.Message}");
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnMenuCreateDocTapped(object sender, EventArgs e)
    {
        var template = _menuTemplate;
        await HideMenuOverlay();
        if (template == null) return;
        
        try
        {
            await Navigation.PushAsync(new AddTemplatedDocumentPage(template, async (doc) =>
            {
                var success = await TemplatedDocumentRepository.AddTemplatedDocumentAsync(doc);
                return success;
            }));
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateListPage] Error creating document: {ex.Message}");
            await DisplayAlert("Error", ex.Message, "OK");
        }
    }

    private async void OnMenuDeleteTapped(object sender, EventArgs e)
    {
        var template = _menuTemplate;
        await HideMenuOverlay();
        if (template == null) return;
        
        try
        {
            var authService = Services.AuthenticationService.Instance;
            var userId = await authService.GetUserIdAsync();
            if (!userId.HasValue) return;
            await DeleteTemplateAsync(template, userId.Value);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateListPage] Error deleting template: {ex.Message}");
            await DisplayAlert("Error", ex.Message, "OK");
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
                await DisplayAlert("Success", $"Template '{template.Name}' duplicated successfully!", "OK");
                await LoadTemplatesAsync();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateListPage] Error duplicating template: {ex.Message}");
            await DisplayAlert("Error", $"Failed to duplicate template: {ex.Message}", "OK");
        }
        finally
        {
            IsRefreshing = false;
        }
    }

    private async Task DeleteTemplateAsync(DocumentTemplate template, Guid userId)
    {
        var confirm = await DisplayAlert(
            "Delete Template",
            $"Are you sure you want to delete '{template.Name}'? This action cannot be undone.",
            "Delete",
            "Cancel");

        if (!confirm) return;

        try
        {
            IsRefreshing = true;
            Debug.WriteLine($"[TemplateListPage] Deleting template: {template.Name}");
            
            var success = await TemplateRepository.DeleteTemplateAsync(template.Id, userId);
            
            if (success)
            {
                Debug.WriteLine($"[TemplateListPage] Template deleted successfully");
                await DisplayAlert("Success", "Template deleted successfully!", "OK");
                await LoadTemplatesAsync();
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[TemplateListPage] Error deleting template: {ex.Message}");
            await DisplayAlert("Error", $"Failed to delete template: {ex.Message}", "OK");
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
