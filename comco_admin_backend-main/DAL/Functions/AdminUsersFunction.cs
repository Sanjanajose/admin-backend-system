using DAL.DataContext;
using DAL.Entities;
using DAL.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DAL.Functions
{
    public class AdminUsersFunction : IAdminUsers
    {
        public async Task<AdminUsers> AddSignup(string name, string type, string password, int roleId)
        {
            try {
                AdminUsers newUser = new AdminUsers
                {
                    name = name,
                    type = type,
                    password = password,
                    RolesId = roleId
                };
                using (var context = new DBContext(DBContext.ops.dboptions))
                {
                    await context.adminusers.AddAsync(newUser);
                    await context.SaveChangesAsync();
                }

                return newUser;
            }
            catch (DbUpdateException dbEx)
            {
                // Check for unique constraint violation on name field
                if (dbEx.InnerException?.Message.Contains("IX_adminusers_name", StringComparison.OrdinalIgnoreCase) == true ||
                    dbEx.InnerException?.Message.Contains("UNIQUE KEY constraint", StringComparison.OrdinalIgnoreCase) == true ||
                    dbEx.InnerException?.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) == true)
                {
                    throw new Exception("A user with this email already exists.");
                }
                // Check for foreign key constraint violation on RolesId
                else if (dbEx.InnerException?.Message.Contains("FOREIGN KEY constraint", StringComparison.OrdinalIgnoreCase) == true ||
                         dbEx.InnerException?.Message.Contains("FK_AdminUsers_Roles", StringComparison.OrdinalIgnoreCase) == true)
                {
                    throw new Exception("Invalid role selected. Please select a valid role.");
                }
                else
                {
                    // Navigate through inner exceptions to find the actual SQL error
                    Exception? innerEx = dbEx.InnerException;
                    string errorMessage = dbEx.Message;
                    while (innerEx != null)
                    {
                        errorMessage = innerEx.Message;
                        innerEx = innerEx.InnerException;
                    }
                    throw new Exception(errorMessage);
                }
            }
            catch (Exception ex)
            {
                    throw new Exception(ex.Message);
            }
        }

        public async Task<List<AdminUsers>> GetAllSignup()
        {
            List<AdminUsers> Signup = new List<AdminUsers>();
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                Signup = await context.adminusers.OrderByDescending(s => s.id).ToListAsync();

            }
            return Signup;
        }

        public async Task<AdminUsers> UpdateSignup(string id, string name, string type, string password, int roleId)
        {
            try
            {
                using (var context = new DBContext(DBContext.ops.dboptions))
                {
                    var get = context.adminusers.FirstOrDefault(x => x.id == (Convert.ToInt32(id)));
                
                    if (get == null)
                    {
                        throw new Exception("User not found");
                    }

                    get.name = name;
                    get.type = type;
                    get.password = password;
                    get.RolesId = roleId;

                    context.adminusers.Update(get);
                    await context.SaveChangesAsync();

                    return get;
                }
            }
            catch (DbUpdateException dbEx)
            {
                // Check for unique constraint violation on name field
                if (dbEx.InnerException?.Message.Contains("IX_adminusers_name", StringComparison.OrdinalIgnoreCase) == true ||
                    dbEx.InnerException?.Message.Contains("UNIQUE KEY constraint", StringComparison.OrdinalIgnoreCase) == true ||
                    dbEx.InnerException?.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) == true)
                {
                    throw new Exception("A user with this email already exists.");
                }
                // Check for foreign key constraint violation on RolesId
                else if (dbEx.InnerException?.Message.Contains("FOREIGN KEY constraint", StringComparison.OrdinalIgnoreCase) == true ||
                         dbEx.InnerException?.Message.Contains("FK_AdminUsers_Roles", StringComparison.OrdinalIgnoreCase) == true)
                {
                    throw new Exception("Invalid role selected. Please select a valid role.");
                }
                else
                {
                    // Navigate through inner exceptions to find the actual SQL error
                    Exception? innerEx = dbEx.InnerException;
                    string errorMessage = dbEx.Message;
                    while (innerEx != null)
                    {
                        errorMessage = innerEx.Message;
                        innerEx = innerEx.InnerException;
                    }
                    throw new Exception(errorMessage);
                }
            }
            catch (Exception ex)
            {
                throw new Exception(ex.Message);
            }
        }

        public AdminUsers? getbyidSignup(string id)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var getbyID = context.adminusers.FirstOrDefault(x => x.id == Convert.ToInt64(id));

                return getbyID;


            }
        }
        public AdminUsers? GetLogin(AdminUsers obj)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var getbyID = context.adminusers
                    .Include(r => r.Roles)
                    .ThenInclude(ra => ra!.RolesAbilities!)
                    .ThenInclude(a => a.Abilities!)
                    .FirstOrDefault(x => x.name == obj.name && x.password == obj.password);

                return getbyID;
            }
        }
        public AdminUsers DeleteSignup(string id)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                var getbyID = context.adminusers.FirstOrDefault(x => x.id == Convert.ToInt64(id));
                if (getbyID != null)
                {
                    context.Remove(getbyID);
                    context.SaveChanges();


                    return getbyID;

                }
                throw new Exception("No user found");

            }

            throw new Exception("User cannot be deleted");
        }

        public List<EmailLog> GetEmailLogs(int? userId)
        {
            using (var context = new DBContext(DBContext.ops.dboptions))
            {
                if (userId != null)
                {
                    int? role = context.adminusers.FirstOrDefault(u => u.id == userId.Value)?.RolesId;

                    if (role != null && role == 1) {
                        return context.EmailLogs
                        .OrderByDescending(x => x.SentOn)
                        .ToList();
                    }

                    return context.EmailLogs
                        .Where(x => x.AdminUsersId == userId.Value)
                        .OrderByDescending(x => x.SentOn)
                        .ToList();
                }
                var logs = context.EmailLogs
                    .OrderByDescending(x => x.SentOn)
                    .ToList();

                return logs;
            }
        }
    }
}
