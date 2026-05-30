using DAL.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Interfaces
{
    public interface IAdminUsers
    {
        Task<AdminUsers> AddSignup(string name, string type, string password, int role);
        Task<List<AdminUsers>> GetAllSignup();

        AdminUsers DeleteSignup(string id);
        AdminUsers? getbyidSignup(string id);
        Task<AdminUsers> UpdateSignup(string id, string name, string type, string password, int roleId);

        AdminUsers? GetLogin(AdminUsers obj);

        public List<EmailLog> GetEmailLogs(int? userId = null);

    }
}
