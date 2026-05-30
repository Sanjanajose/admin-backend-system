using DAL.Entities;
using DAL.Interfaces;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace LOGIC.SettingsLogic
{
    public class NotificationLogic
    {
        private readonly INotification _notification;

        public NotificationLogic(INotification notification)
        {
            _notification = notification;
        }

        public async Task<List<Notification>> GetUserNotifications(int userId)
        {
            return await _notification.GetNotificationsByUserId(userId);
        }

        public async Task<bool> CreateNotification(int userId, string message)
        {
            return await _notification.CreateNotification(userId, message);
        }

        public async Task<bool> ClearAllNotifications(int userId)
        {
            return await _notification.ClearAllNotifications(userId);
        }
    }
}

