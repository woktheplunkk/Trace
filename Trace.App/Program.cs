using Trace.App.Views;
using Trace.Controllers;
using Trace.Model;
using Trace.Model.Persistence;

namespace Trace.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        var savePath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Slead", "profile.json");
        var controller = new GameController(Campaign.Default(), new JsonProfileStorage(savePath));
        var settingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "Slead", "settings.json");

        Application.Run(new MainForm(controller, settingsPath));
    }
}
