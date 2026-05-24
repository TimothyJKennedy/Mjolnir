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
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}
