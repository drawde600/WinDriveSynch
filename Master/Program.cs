using Master.Data;
using Master.Forms;
using Master.Services;

namespace Master;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        var db = new MasterDatabase();
        db.Initialize();

        var backup = new BackupService(db);
        backup.RunIfDue();
        backup.StartDailyTimer();

        var form = new MainForm();
        Application.Run(form);

        backup.Stop();
    }
}
