namespace BinCopy
{
    internal static class Program
    {
        /// <summary>
        ///  The main entry point for the application.
        /// </summary>
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // Create form but don't show it - it lives in the system tray
            var form = new Form1();
            form.Show();
            form.Hide();

            Application.Run();
        }
    }
}