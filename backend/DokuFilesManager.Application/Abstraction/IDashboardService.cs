using DokuFilesManager.Contracts.Dashboard;

namespace DokuFilesManager.Application.Abstraction;

public interface IDashboardService
{
    Task<DashboardResponse> GetDashboard(CancellationToken ct = default);
}
