namespace Mjolnir;

static class Program
{
    private const string SingleInstanceMutexName = "Mjolnir.TaskbarCenter.SingleInstance";

    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, SingleInstanceMutexName, out bool createdNew);
        if (!createdNew)
        {
            MessageBox.Show(
                "Mjolnir is already running. Check the system tray.",
                "Mjolnir",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
