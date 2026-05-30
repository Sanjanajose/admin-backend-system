using DAL.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DAL.Entities;
using DAL.DataContext;
using Microsoft.EntityFrameworkCore;

namespace DAL.Functions
{
    public class LoggingFunction : ILogging
    {
        private readonly DBContext _context;
        public LoggingFunction(DBContext context)
        {
            _context = context;
        }

        public async Task<List<Logs>> GetUserLogs(int userId)
        {
            AdminUsers? user = await _context.adminusers.FindAsync(userId) ?? throw new Exception("User not found");
            
            Boolean isSuperAdmin = user.RolesId == 1;

            return await _context.Logs
                .Where(log => isSuperAdmin ? true : log.AdminUsersId == userId)
                .Include(log => log.AdminUsers)
                .Include(log => log.RegUsers)
                .OrderByDescending(log => log.CreatedAt)
                .ToListAsync();
        }

        public async Task<List<Logs>> GetRegUserLogs(int userId)
        {
            registeration? user = await _context.reg.FindAsync(userId) ?? throw new Exception("User not found");

            return await _context.Logs
                .Where(log => log.UserId == userId)
                .Include(log => log.AdminUsers)
                .Include(log => log.RegUsers)
                .OrderByDescending(log => log.CreatedAt)
                .ToListAsync();
        }

        public Logs AddLog(int userId, string loggable, int loggableId, string actionType, string message)
        {
            // Auto-detect if user is admin or regular user
            var adminUser = _context.adminusers.Find(userId);
            bool isAdmin = adminUser != null;

            Logs newLog = new Logs
            {
                AdminUsersId = isAdmin ? userId : null,
                UserId = isAdmin ? null : userId,
                Loggable = loggable,
                LoggableId = loggableId,
                ActionType = actionType,
                Message = message,
            };

            _context.Logs.Add(newLog);
            _context.SaveChanges();

            return newLog;
        }

        public Logs AddLogForRegUser(int userId, string loggable, int loggableId, string actionType, string message)
        {
            // Keep for backward compatibility - calls AddLog which auto-detects
            return AddLog(userId, loggable, loggableId, actionType, message);
        }

        public class LogsResponse
        {
            public int Total { get; set; }
            public List<Logs> Data { get; set; } = new List<Logs>();
        }
        public async Task<LogsResponse> GetAllLogs(
            int page = 1,
            int pageSize = 20,
            string? filter = null,
            int? userId = null
        )
        {
            if (page <= 0) page = 1;
            if (pageSize <= 0) pageSize = 20;

            var query = _context.Logs
                .Include(log => log.AdminUsers)
                .Include(log => log.RegUsers)
                .AsQueryable();

            if (userId.HasValue)
            {
                var adminUser = await _context.adminusers.FindAsync(userId.Value);

                if (adminUser != null)
                {
                    bool isSuperAdmin = adminUser.RolesId == 1;
                    query = query.Where(log => isSuperAdmin || log.AdminUsersId == userId.Value);
                }
                else
                {
                    query = query.Where(log => log.UserId == userId.Value);
                }
            }
            else if (!string.IsNullOrWhiteSpace(filter))
            {
                filter = filter.Trim().ToLowerInvariant();

                query = query.Where(log =>
                    log.Message != null &&
                    log.Message.ToLower().Contains(filter)
                );
            }

            var total = await query.CountAsync();

            var data = await query
                .OrderByDescending(log => log.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return new LogsResponse
            {
                Total = total,
                Data = data
            };
        }
    }
}
