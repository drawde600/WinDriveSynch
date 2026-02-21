namespace Master.Forms;

public partial class ProfileManagerForm : Form
{
    public ProfileManagerForm()
    {
        InitializeComponent();
    }

    private void ProfileManagerForm_Load(object sender, EventArgs e)
    {
        if (DesignMode) return;
    }
}
