using FCA_MauiApp.Pages;
using FCA_MauiApp.Pages.Admin;

namespace FCA_MauiApp
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();

            // Register routes for navigation
            Routing.RegisterRoute("register", typeof(RegisterPage));

            // Admin routes (for navigation from sidebar)
            Routing.RegisterRoute("admin/profile", typeof(DashboardPage)); // Placeholder - reusing Dashboard
            Routing.RegisterRoute("admin/settings", typeof(DashboardPage)); // Placeholder - reusing Dashboard
        }
    }
}

