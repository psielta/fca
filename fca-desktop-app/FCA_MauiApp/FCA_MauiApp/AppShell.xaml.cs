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

            // Todo routes (for detail navigation)
            Routing.RegisterRoute("tododetail", typeof(TodoListDetailPage));
        }
    }
}

