using DAL.Entities;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace DAL.Interfaces
{
    public interface INotification
    {
        Task<List<Notification>> GetNotificationsByUserId(int userId);
        Task<bool> CreateNotification(int userId, string message);
        Task<bool> ClearAllNotifications(int userId);
    }
}

