using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using UserManagement.Data;

namespace UserManagment.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _context;

        public ReportsController(AppDbContext context)
        {
            _context = context;
        }

        // ОТЧЁТ №1: Сводная статистика и расчёт активности по подразделениям (Алгоритм №2)
        [HttpGet("summary")]
        public async Task<IActionResult> GetSummaryReport()
        {
            var thirtyDaysAgo = DateTime.UtcNow.AddDays(-30);

            var totalUsers = await _context.Users.CountAsync();
            var activeUsers = await _context.Users.CountAsync(u => u.IsActive);
            var blockedUsers = totalUsers - activeUsers;
            var adminsCount = await _context.Users.CountAsync(u => u.Role == "Admin");

            var departmentsStats = await _context.Departments
                .AsNoTracking()
                .Select(d => new
                {
                    DepartmentName = d.Name,
                    TotalUsers = d.Users.Count,
                    ActiveUsers = d.Users.Count(u => u.IsActive),
                    RecentLoginsCount = d.Users.SelectMany(u => u.Sessions)
                        .Count(s => s.IsSuccess && s.LoginTime >= thirtyDaysAgo),
                    ActivityRatePercent = d.Users.Count == 0
                        ? 0
                        : Math.Round((double)d.Users.Count(u => u.IsActive) / d.Users.Count * 100, 1)
                })
                .OrderByDescending(x => x.RecentLoginsCount)
                .ToListAsync();

            return Ok(new
            {
                GeneratedAt = DateTime.UtcNow,
                GeneralMetrics = new
                {
                    TotalUsers = totalUsers,
                    ActiveUsers = activeUsers,
                    BlockedUsers = blockedUsers,
                    AdminsCount = adminsCount,
                    RegularUsersCount = totalUsers - adminsCount
                },
                DepartmentsActivity = departmentsStats
            });
        }

        // ОТЧЁТ №2: Отчёт по безопасности (неудачные входы и инциденты блокировки)
        [HttpGet("security")]
        public async Task<IActionResult> GetSecurityReport([FromQuery] int days = 7)
        {
            var sinceDate = DateTime.UtcNow.AddDays(-days);

            var failedLogins = await _context.UserSessions
                .AsNoTracking()
                .Where(s => !s.IsSuccess && s.LoginTime >= sinceDate)
                .CountAsync();

            var successfulLogins = await _context.UserSessions
                .AsNoTracking()
                .Where(s => s.IsSuccess && s.LoginTime >= sinceDate)
                .CountAsync();

            var securityEvents = await _context.AuditLogs
                .AsNoTracking()
                .Where(a => a.Timestamp >= sinceDate &&
                           (a.Action == "AutoBlocked" || a.Action == "UserBlocked" || a.Action == "RoleChanged"))
                .OrderByDescending(a => a.Timestamp)
                .Select(a => new
                {
                    a.Timestamp,
                    a.Action,
                    a.Details
                })
                .ToListAsync();

            return Ok(new
            {
                PeriodDays = days,
                SuccessfulLogins = successfulLogins,
                FailedLogins = failedLogins,
                IncidentsCount = securityEvents.Count,
                Incidents = securityEvents
            });
        }
    }
}
