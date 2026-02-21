namespace Client.Forms;

public partial class DebugForm : Form
{
    public DebugForm()
    {
        InitializeComponent();
    }

    private void DebugForm_Load(object sender, EventArgs e)
    {
        if (DesignMode) return;
    }
}
