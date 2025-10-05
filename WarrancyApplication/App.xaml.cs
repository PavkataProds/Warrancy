using WarrancyApplication.Views.Shared;

namespace WarrancyApplication
{
    public partial class App : Application
    {
        public App()
        {
            InitializeComponent();
            LoadWarranties();
        }

        private async void LoadWarranties()
        {
            // TODO: Replace this with actual user ID from your authentication system
            var userId = Guid.Parse("789e4567-e89b-12d3-a456-426614174000");
            await WarrantyRepository.LoadUserWarrantiesAsync(userId);
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(new AppShell());
        }
    }
}