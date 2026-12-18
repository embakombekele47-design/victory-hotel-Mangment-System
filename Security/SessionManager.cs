using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.Security
{
    /// <summary>Remembers who is logged in. Services call Require() before sensitive work.</summary>
    public static class SessionManager
    {
        public static UserAccount? CurrentUser { get; private set; }
        public static bool IsLoggedIn => CurrentUser != null;

        public static void Start(UserAccount user) => CurrentUser = user;
        public static void Logout() => CurrentUser = null;

        public static bool CanView(AppModule module) =>
            CurrentUser != null && PermissionMap.CanView(CurrentUser.Role, module);

        public static bool CanEdit(AppModule module) =>
            CurrentUser != null && PermissionMap.CanEdit(CurrentUser.Role, module);

        /// <summary>Throws if the current user lacks the needed access (second line of defense after hiding buttons).</summary>
        public static void Require(AppModule module, AccessLevel needed)
        {
            if (CurrentUser == null)
                throw new UnauthorizedAccessException("You must be logged in.");

            if (PermissionMap.GetAccess(CurrentUser.Role, module) < needed)
                throw new UnauthorizedAccessException("You do not have permission to perform this action.");
        }
    }
}