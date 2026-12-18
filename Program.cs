using VictoryHotelManagementSystem.BusinessLogic;
using VictoryHotelManagementSystem.Security;
using VictoryHotelManagementSystem.UI;

namespace VictoryHotelManagementSystem
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            ApplicationConfiguration.Initialize();

            // Show a friendly message instead of crashing on an unexpected error
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) =>
                MessageBox.Show("An unexpected error occurred. Please try again.\nIf it keeps happening, contact the administrator.",
                    "Victory Hotel", MessageBoxButtons.OK, MessageBoxIcon.Error);

            // SQL Server may still be starting after the computer was switched on, so retry a few times
            const int maxAttempts = 4;
            for (int attempt = 1; ; attempt++)
            {
                try
                {
                    new AuthService().EnsureInitialPasswords();
                    break;
                }
                catch (Exception ex)
                {
                    if (attempt >= maxAttempts)
                    {
                        MessageBox.Show(
                            "The application cannot connect to the database.\n\n" +
                            "Please check that the SQL Server (SQLEXPRESS) service is running, then open the program again.\n\n" +
                            ex.Message,
                            "Startup Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                        return;
                    }

                    var answer = MessageBox.Show(
                        "Cannot connect to the database yet. SQL Server may still be starting.\n\n" +
                        $"Try again? (attempt {attempt} of {maxAttempts - 1})",
                        "Victory Hotel", MessageBoxButtons.RetryCancel, MessageBoxIcon.Warning);
                    if (answer == DialogResult.Cancel) return;

                    System.Threading.Thread.Sleep(3000);
                }
            }

            while (true)
            {
                using (var login = new LoginForm())
                {
                    if (login.ShowDialog() != DialogResult.OK) return;
                }

                using (var main = new MainForm())
                {
                    Application.Run(main);
                }

                // LOG OUT clears the session, so the login shows again.
                // Closing with X keeps the session, so the program exits.
                if (SessionManager.IsLoggedIn) return;
            }
        }
    }
}