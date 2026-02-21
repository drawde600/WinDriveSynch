namespace Master.Forms;

public partial class MainForm : Form
{
    public MainForm()
    {
        InitializeComponent();
    }

    private void MainForm_Load(object sender, EventArgs e)
    {
        if (DesignMode) return;
        // Service wiring goes here (Phase 4+)
    }
}
