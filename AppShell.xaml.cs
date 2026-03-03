namespace Esp32Medication
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            // Register route to the ConnectionPopup page so it can be opened via routing
            Routing.RegisterRoute("connectionpopup", typeof(Pages.ConnectionPopup));
        }
    }
}
