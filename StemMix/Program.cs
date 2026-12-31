namespace StemMix;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        try
        {
            using (var splash = new StartupSplashForm())
            {
                splash.ShowDialog();
            }
            var mainForm = new MainForm();
            WindowLayout.Attach(mainForm);
            Application.Run(mainForm);
        }
        catch (Exception ex)
        {
            AppLog.Write($"FATAL: {ex}");
            MessageBox.Show($"Erro ao iniciar o aplicativo:\n\n{ex.Message}", "StemMix",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
