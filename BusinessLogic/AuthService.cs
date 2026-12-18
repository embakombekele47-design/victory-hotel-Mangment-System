using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public record LoginResult(bool Success, string Message, UserAccount? User = null);

    public class AuthService
    {
        private const int MaxFailedAttempts = 5;
        private static readonly TimeSpan LockDuration = TimeSpan.FromMinutes(1);

        // In-memory lockout counters (reset when the program closes)
        private static readonly Dictionary<string, (int Count, DateTime LockedUntil)> Failures =
            new(StringComparer.OrdinalIgnoreCase);

        // Used so an unknown username takes the same time as a wrong password
        private static readonly string DummyHash = PasswordHasher.Hash("dummy-password-for-timing");

        private readonly UserRepository _users = new();

        // TEST passwords for the sample users. Change them before real use.
        private static readonly Dictionary<string, string> InitialPasswords =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["admin"] = "Admin@123",
                ["reception1"] = "Recept@123",
                ["accountant1"] = "Account@123",
                ["manager1"] = "Manager@123",
            };

        /// <summary>Replaces the PENDING_HASH placeholders with real PBKDF2 hashes (runs once, then does nothing).</summary>
        public void EnsureInitialPasswords()
        {
            foreach (var (userId, username) in _users.GetUsersWithPendingPassword())
            {
                if (InitialPasswords.TryGetValue(username, out string? pwd))
                    _users.SetPasswordHash(userId, PasswordHasher.Hash(pwd));
            }
        }

        public LoginResult Login(string username, string password)
        {
            username = (username ?? "").Trim();
            password ??= "";

            if (username.Length == 0 || password.Length == 0)
                return new LoginResult(false, "Please enter username and password.");

            lock (Failures)
            {
                if (Failures.TryGetValue(username, out var f) && f.LockedUntil > DateTime.Now)
                {
                    int secs = (int)Math.Ceiling((f.LockedUntil - DateTime.Now).TotalSeconds);
                    return new LoginResult(false, $"Too many failed attempts. Try again in {secs} seconds.");
                }
            }

            UserAccount? user = _users.GetByUsername(username);
            bool passwordOk = PasswordHasher.Verify(password, user?.PasswordHash ?? DummyHash) && user != null;

            if (!passwordOk)
            {
                RegisterFailure(username);
                return new LoginResult(false, "Invalid username or password.");
            }

            if (!user!.IsActive)
                return new LoginResult(false, "This account is disabled. Please contact the administrator.");

            lock (Failures) { Failures.Remove(username); }

            _users.UpdateLastLogin(user.UserId);
            user.PasswordHash = "";          // never keep the hash in memory after login
            return new LoginResult(true, "Login successful.", user);
        }

        private static void RegisterFailure(string username)
        {
            lock (Failures)
            {
                Failures.TryGetValue(username, out var f);
                int count = f.Count + 1;
                DateTime until = count >= MaxFailedAttempts ? DateTime.Now.Add(LockDuration) : DateTime.MinValue;
                if (count >= MaxFailedAttempts) count = 0;
                Failures[username] = (count, until);
            }
        }
    }
}