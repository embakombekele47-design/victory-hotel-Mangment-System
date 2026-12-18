using System.Globalization;
using System.Text.RegularExpressions;
using Microsoft.Data.SqlClient;
using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class SettingsService
    {
        private readonly SettingsRepository _repo = new();

        public Dictionary<string, string> GetAll()
        {
            SessionManager.Require(AppModule.Settings, AccessLevel.View);
            return _repo.GetAll();
        }

        public OperationResult Save(string name, string address, string currency, decimal taxPercent)
        {
            try
            {
                SessionManager.Require(AppModule.Settings, AccessLevel.Edit);

                name = (name ?? "").Trim();
                address = (address ?? "").Trim();
                currency = (currency ?? "").Trim().ToUpperInvariant();

                if (name.Length == 0) return OperationResult.Fail("Hotel name is required.");
                if (name.Length > 100) return OperationResult.Fail("Hotel name must be 100 characters or fewer.");
                if (address.Length > 200) return OperationResult.Fail("Address must be 200 characters or fewer.");
                if (!Regex.IsMatch(currency, "^[A-Z]{3}$"))
                    return OperationResult.Fail("Currency must be a 3-letter code (for example ETB).");
                if (taxPercent < 0 || taxPercent > 100)
                    return OperationResult.Fail("Tax rate must be between 0 and 100.");

                _repo.Save(new Dictionary<string, string>
                {
                    ["HotelName"] = name,
                    ["HotelAddress"] = address,
                    ["Currency"] = currency,
                    ["TaxRatePercent"] = Math.Round(taxPercent, 2).ToString("0.##", CultureInfo.InvariantCulture)
                });
                return OperationResult.Ok(
                    "Settings saved. The new tax rate is applied when a bill is next recalculated " +
                    "(adding a service, recording a payment or check-out).");
            }
            catch (UnauthorizedAccessException ex)
            {
                return OperationResult.Fail(ex.Message);
            }
            catch (SqlException)
            {
                return OperationResult.Fail("Database error. Please try again or contact the administrator.");
            }
        }
    }
}