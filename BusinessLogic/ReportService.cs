using System.Data;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class ReportService
    {
        private readonly ReportRepository _repo = new();

        public static readonly List<ReportDefinition> Catalog = new()
        {
            new(ReportKind.DailyRevenue,   "Daily revenue",    "Payments received, grouped by day.",                         DatePreset.Today),
            new(ReportKind.WeeklyRevenue,  "Weekly revenue",   "Payments received, grouped by week (weeks start on Monday).", DatePreset.Last7Days),
            new(ReportKind.MonthlyRevenue, "Monthly revenue",  "Payments received, grouped by month.",                       DatePreset.ThisMonth),
            new(ReportKind.YearlyRevenue,  "Yearly revenue",   "Payments received, grouped by year.",                        DatePreset.ThisYear),
            new(ReportKind.RoomOccupancy,  "Room occupancy",   "Nights each room was occupied (checked-in and checked-out stays) and the occupancy rate.", DatePreset.ThisMonth),
            new(ReportKind.AvailableRooms, "Available rooms",  "Rooms that are free for the WHOLE selected period (not in maintenance, no reservation).",   DatePreset.Today),
            new(ReportKind.Reservations,   "Reservations",     "Reservations whose check-in date is in the period.",         DatePreset.ThisMonth),
            new(ReportKind.GuestHistory,   "Guest history",    "Guests with reservations (by check-in date) in the period.", DatePreset.ThisYear),
            new(ReportKind.CheckIns,       "Check-in report",  "Guests checked in during the period.",                       DatePreset.Today),
            new(ReportKind.CheckOuts,      "Check-out report", "Guests checked out during the period.",                      DatePreset.Today),
            new(ReportKind.Payments,       "Payment report",   "Every payment received in the period.",                      DatePreset.ThisMonth),
            new(ReportKind.UnpaidBills,    "Unpaid bills",     "Bills with an outstanding balance (by bill date).",          DatePreset.ThisYear),
            new(ReportKind.Employees,      "Employee report",  "Employee information and their activity in the period.",     DatePreset.ThisMonth),
        };

        private static bool IsAllowed(ReportKind kind, string role) => kind switch
        {
            ReportKind.DailyRevenue or ReportKind.WeeklyRevenue or ReportKind.MonthlyRevenue or
            ReportKind.YearlyRevenue or ReportKind.Payments or ReportKind.UnpaidBills
                => role is UserRoles.Administrator or UserRoles.Manager or UserRoles.Accountant,

            ReportKind.Employees
                => role is UserRoles.Administrator or UserRoles.Manager,

            _ => role is UserRoles.Administrator or UserRoles.Manager or UserRoles.Receptionist
        };

        /// <summary>Reports the current user may open.</summary>
        public List<ReportDefinition> GetAvailable()
        {
            SessionManager.Require(AppModule.Reports, AccessLevel.View);
            string role = SessionManager.CurrentUser!.Role;
            return Catalog.Where(d => IsAllowed(d.Kind, role)).ToList();
        }

        /// <summary>Builds a report. Returns the report, or an error message.</summary>
        public (ReportResult? Report, string Error) Generate(ReportKind kind, DateTime from, DateTime to)
        {
            try
            {
                SessionManager.Require(AppModule.Reports, AccessLevel.View);
                UserAccount user = SessionManager.CurrentUser!;

                if (!IsAllowed(kind, user.Role))
                    return (null, "You do not have permission to open this report.");

                from = from.Date;
                to = to.Date;
                if (to < from) return (null, "The 'To' date must not be earlier than the 'From' date.");
                if ((to - from).TotalDays > 1830) return (null, "The period is too long (maximum 5 years).");

                bool finance = user.Role is UserRoles.Administrator or UserRoles.Manager or UserRoles.Accountant;
                bool salary = user.Role == UserRoles.Administrator;

                DataTable table = kind switch
                {
                    ReportKind.DailyRevenue or ReportKind.WeeklyRevenue or
                    ReportKind.MonthlyRevenue or ReportKind.YearlyRevenue => _repo.Revenue(kind, from, to),
                    ReportKind.RoomOccupancy => _repo.RoomOccupancy(from, to),
                    ReportKind.AvailableRooms => _repo.AvailableRooms(from, to),
                    ReportKind.Reservations => _repo.Reservations(from, to),
                    ReportKind.GuestHistory => _repo.GuestHistory(from, to, finance),
                    ReportKind.CheckIns => _repo.CheckIns(from, to),
                    ReportKind.CheckOuts => _repo.CheckOuts(from, to),
                    ReportKind.Payments => _repo.Payments(from, to),
                    ReportKind.UnpaidBills => _repo.UnpaidBills(from, to),
                    _ => _repo.Employees(from, to, salary)
                };

                var report = new ReportResult
                {
                    Title = Catalog.First(c => c.Kind == kind).Name,
                    Period = from == to ? $"{from:yyyy-MM-dd}" : $"{from:yyyy-MM-dd} to {to:yyyy-MM-dd}",
                    Table = table,
                    Summary = BuildSummary(kind, table),
                    GeneratedAt = DateTime.Now,
                    GeneratedBy = $"{user.FullName} ({user.Role})"
                };
                return (report, "");
            }
            catch (UnauthorizedAccessException ex)
            {
                return (null, ex.Message);
            }
            catch (SqlException)
            {
                return (null, "Could not generate the report. Please check the database connection.");
            }
        }

        // ------------------------------------------------------------------ summaries
        private static decimal Sum(DataTable t, string column) =>
            t.Columns.Contains(column)
                ? t.AsEnumerable().Sum(r => r.IsNull(column) ? 0m : Convert.ToDecimal(r[column]))
                : 0m;

        private static List<string> BuildSummary(ReportKind kind, DataTable t)
        {
            int rows = t.Rows.Count;
            var s = new List<string>();

            switch (kind)
            {
                case ReportKind.DailyRevenue:
                case ReportKind.WeeklyRevenue:
                case ReportKind.MonthlyRevenue:
                case ReportKind.YearlyRevenue:
                    s.Add($"Total revenue: {Sum(t, "Total (ETB)"):N2} ETB   |   Payments: {Sum(t, "Payments"):N0}");
                    s.Add($"Cash: {Sum(t, "Cash (ETB)"):N2}   |   Card: {Sum(t, "Card (ETB)"):N2}   |   Online: {Sum(t, "Online (ETB)"):N2}");
                    break;

                case ReportKind.RoomOccupancy:
                    decimal occupied = Sum(t, "Nights occupied");
                    decimal available = Sum(t, "Nights in period");
                    decimal pct = available == 0 ? 0 : occupied / available * 100m;
                    s.Add($"Average occupancy: {pct:N1}%   |   Occupied room-nights: {occupied:N0} of {available:N0}");
                    break;

                case ReportKind.AvailableRooms:
                    s.Add($"{rows} room(s) are free for the whole period.");
                    break;

                case ReportKind.Reservations:
                    string byStatus = string.Join("   |   ",
                        t.AsEnumerable().GroupBy(r => r.Field<string>("Status"))
                         .Select(g => $"{g.Key}: {g.Count()}"));
                    decimal expected = t.AsEnumerable()
                        .Where(r => r.Field<string>("Status") != "Cancelled")
                        .Sum(r => Convert.ToDecimal(r["Total (ETB)"]));
                    s.Add($"{rows} reservation(s)   |   {byStatus}");
                    s.Add($"Expected room revenue (cancelled excluded): {expected:N2} ETB");
                    break;

                case ReportKind.GuestHistory:
                    s.Add($"{rows} guest(s)   |   {Sum(t, "Reservations"):N0} reservation(s)   |   {Sum(t, "Nights"):N0} night(s)");
                    if (t.Columns.Contains("Paid (ETB)"))
                        s.Add($"Total paid: {Sum(t, "Paid (ETB)"):N2} ETB");
                    break;

                case ReportKind.CheckIns:
                    s.Add($"{rows} guest(s) checked in.");
                    break;

                case ReportKind.CheckOuts:
                    s.Add($"{rows} guest(s) checked out.");
                    break;

                case ReportKind.Payments:
                    s.Add($"{rows} payment(s)   |   Total received: {Sum(t, "Amount (ETB)"):N2} ETB");
                    s.Add(string.Join("   |   ",
                        new[] { "Cash", "Card", "Online" }.Select(m =>
                            $"{m}: {t.AsEnumerable().Where(r => r.Field<string>("Method") == m).Sum(r => Convert.ToDecimal(r["Amount (ETB)"])):N2}")));
                    break;

                case ReportKind.UnpaidBills:
                    s.Add($"{rows} unpaid bill(s)   |   Total outstanding: {Sum(t, "Balance (ETB)"):N2} ETB");
                    break;

                default:
                    int active = t.AsEnumerable().Count(r => r.Field<string>("Status") == "Active");
                    s.Add($"{rows} employee(s)   |   {active} active");
                    if (t.Columns.Contains("Salary (ETB)"))
                        s.Add($"Monthly salary total (active and inactive): {Sum(t, "Salary (ETB)"):N2} ETB");
                    break;
            }
            return s;
        }
    }
}