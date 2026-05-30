using DAL.Entities;
using DAL.Interfaces;
using Microsoft.AspNetCore.Http;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LOGIC.SettingsLogic
{
    public class AdminUsersLogic
    {
        private IAdminUsers _Signup = new DAL.Functions.AdminUsersFunction();
        

        public async Task<AdminUsers> CreateNewUser(string id, string name, string type, string password, int roleId)
        {
            Console.WriteLine("Role ID: " + roleId); // Debug line to check roleId value
            try
            {
                if (!string.IsNullOrEmpty(id) && Convert.ToInt64(id) > 0)
                {
                    var get = await _Signup.UpdateSignup(id, name, type, password, roleId);
                        Console.WriteLine("Updated User ID: " + get.id); // Debug line to check returned user ID
                    if (get.id > 0)
                    {
                        return get;
                    }
                    else
                    {
                        //return false;
                        throw new Exception("Error while updating user");
                    }

                }
                else
                {
                    var result = await _Signup.AddSignup(name, type, password, roleId);
                    if (result.id > 0)
                    {
                        return result;
                    }
                    else
                    {
                        //return false;
                        throw new Exception("Error while creating user");
                    }

                }

            }
            catch (Exception error)
            {
                //return false;
                throw new Exception(error.Message);
            }
        }

        public async Task<List<AdminUsers>> GetAllSignup()
        {
            List<AdminUsers> getlist = await _Signup.GetAllSignup();
            return getlist;
        }

        public AdminUsers DeleteSignups(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                try
                {
                    var get = _Signup.DeleteSignup(id);
                    return get;

                }
                catch (Exception ex)
                {
                    throw new Exception(ex.Message);
                }

            }
            else
            {
                throw new Exception("User Id is null");
            }

        }

        public AdminUsers getbyidSignups(string id)
        {

            var get = _Signup.getbyidSignup(id);

            return get;


        }
        public AdminUsers Getlogin(AdminUsers obj)
        {

            var get = _Signup.GetLogin(obj);

            return get;


        }

        public List<EmailLog> GetEmailLogs(int? userId
            )
        {
            var get = _Signup.GetEmailLogs(userId);

            return get;

        }
    }
}
