using VictoryHotelManagementSystem.DataAccess;
using VictoryHotelManagementSystem.Models;
using VictoryHotelManagementSystem.Security;

namespace VictoryHotelManagementSystem.BusinessLogic
{
    public class DashboardService
    {
        private readonly DashboardRepository _repo = new();

        public DashboardData GetData()
        {
            // Second line of defense: even if the screen is opened by mistake, the data is protected
            SessionManager.Require(AppModule.Dashboard, AccessLevel.View);

            // Receptionists do not see financial figures
            bool includeFinance = SessionManager.CurrentUser!.Role != UserRoles.Receptionist;
            return _repo.Load(includeFinance);
        }
    }
}
