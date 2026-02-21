using Client.Data;
using Client.Forms;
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

        var server = new NetworkServer();
        server.Start();

#if DEBUG
        var form = new DebugForm();
        form.Initialize(db, server);
        Application.Run(form);
#else
        Application.Run(new TrayApplicationContext(db, server));
#endif

        server.Stop();
        backup.Stop();
    }
}
