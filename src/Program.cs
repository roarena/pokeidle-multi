namespace PokeIdleMulti;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        // Two copies of the app would open the same profiles twice, and the game
        // would kick one of them ("session taken"). Allow only one instance.
        string mutexName = @"Local\PokeIdleMulti.SingleInstance." +
            Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                System.Text.Encoding.UTF8.GetBytes(AppPaths.Root.ToLowerInvariant())))[..16];
        using var mutex = new Mutex(true, mutexName, out bool isFirst);
        if (!isFirst)
        {
            MessageBox.Show(S.AlreadyRunning, "PokeIdle Multi",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        string? selfTest = args.FirstOrDefault(a => a.StartsWith("--selftest", StringComparison.OrdinalIgnoreCase));
        Application.Run(new MainForm(selfTest));
    }
}
