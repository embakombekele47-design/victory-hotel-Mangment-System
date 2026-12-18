using VictoryHotelManagementSystem.Models;

namespace VictoryHotelManagementSystem.Security
{
    public enum AppModule
    {
        Dashboard, Rooms, Guests, Reservations, CheckIn, CheckOut,
        Billing, Payments, Employees, Users, Reports, Settings
    }

    public enum AccessLevel { None = 0, View = 1, Edit = 2 }

    /// <summary>Which role may open which module (the matrix from Phase 1).</summary>
    public static class PermissionMap
    {
        private static readonly Dictionary<string, Dictionary<AppModule, AccessLevel>> Map = new()
        {
            [UserRoles.Administrator] = All(AccessLevel.Edit),

            [UserRoles.Receptionist] = new()
            {
                [AppModule.Dashboard] = AccessLevel.View,
                [AppModule.Rooms] = AccessLevel.View,
                [AppModule.Guests] = AccessLevel.Edit,
                [AppModule.Reservations] = AccessLevel.Edit,
                [AppModule.CheckIn] = AccessLevel.Edit,
                [AppModule.CheckOut] = AccessLevel.Edit,
                [AppModule.Billing] = AccessLevel.View,   // invoices and receipts only
                [AppModule.Reports] = AccessLevel.View,
            },

            [UserRoles.Accountant] = new()
            {
                [AppModule.Dashboard] = AccessLevel.View,
                [AppModule.Billing] = AccessLevel.Edit,
                [AppModule.Payments] = AccessLevel.Edit,
                [AppModule.Reports] = AccessLevel.View,
            },

            [UserRoles.Manager] = new()
            {
                [AppModule.Dashboard] = AccessLevel.View,
                [AppModule.Rooms] = AccessLevel.View,
                [AppModule.Guests] = AccessLevel.View,
                [AppModule.Reservations] = AccessLevel.View,
                [AppModule.CheckIn] = AccessLevel.View,
                [AppModule.CheckOut] = AccessLevel.View,
                [AppModule.Billing] = AccessLevel.View,
                [AppModule.Payments] = AccessLevel.View,
                [AppModule.Employees] = AccessLevel.View,
                [AppModule.Reports] = AccessLevel.View,
            },
        };

        private static Dictionary<AppModule, AccessLevel> All(AccessLevel level)
        {
            var d = new Dictionary<AppModule, AccessLevel>();
            foreach (AppModule m in Enum.GetValues<AppModule>()) d[m] = level;
            return d;
        }

        public static AccessLevel GetAccess(string role, AppModule module)
        {
            if (Map.TryGetValue(role, out var modules) && modules.TryGetValue(module, out var level))
                return level;
            return AccessLevel.None;
        }

        public static bool CanView(string role, AppModule module) => GetAccess(role, module) >= AccessLevel.View;
        public static bool CanEdit(string role, AppModule module) => GetAccess(role, module) == AccessLevel.Edit;
    }
}