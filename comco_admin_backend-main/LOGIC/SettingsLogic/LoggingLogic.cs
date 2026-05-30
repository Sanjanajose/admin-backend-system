using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using DAL.Interfaces;
using DAL.Entities;

namespace LOGIC.SettingsLogic
{
    public class LoggingLogic
    {
        private readonly ILogging _logger;

        public LoggingLogic(ILogging logger)
        {
            _logger = logger;
        }

        public Logs AddLog(int userId, string loggable, int loggableId, string actionType, string message)
        {
            return _logger.AddLog(userId, loggable, loggableId, actionType, message);
        }

        public Logs AddLogForRegUser(int userId, string loggable, int loggableId, string actionType, string message)
        {
            return _logger.AddLogForRegUser(userId, loggable, loggableId, actionType, message);
        }

        public async Task<List<Logs>> GetUserLogs(int userId)
        {
            return await _logger.GetUserLogs(userId);
        }

        public async Task<List<Logs>> GetRegUserLogs(int userId)
        {
            return await _logger.GetRegUserLogs(userId);
        }

        public async Task<DAL.Functions.LoggingFunction.LogsResponse> GetAllLogs(int page, int pageSize, string? filter = null, int? userId = null)
        {
            return await _logger.GetAllLogs(page, pageSize, filter, userId);
        }
    }
}
