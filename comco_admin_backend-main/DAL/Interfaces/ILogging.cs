using DAL.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using static DAL.Functions.LoggingFunction;

namespace DAL.Interfaces
{
    public interface ILogging
    {
        Logs AddLog(int userId, string loggable, int loggableId, string actionType, string message);
        Logs AddLogForRegUser(int userId, string loggable, int loggableId, string actionType, string message);
        Task<List<Logs>> GetUserLogs(int userId);
        Task<List<Logs>> GetRegUserLogs(int userId);
        Task<LogsResponse> GetAllLogs(int page, int pageSize, string? filter = null, int? userId = null);

    }
}
