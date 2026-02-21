using Client.Data;
using Client.Services;

namespace Client;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var db = new ClientDatabase();
        db.Initialize();

        var backup = new BackupService(db);
        backup.RunIfDue();
        backup.StartDailyTimer();

        // Phase 3 will replace this with #if DEBUG / TrayApplicationContext
        Application.Run(new System.Windows.Forms.Form());

        backup.Stop();
    }
}
