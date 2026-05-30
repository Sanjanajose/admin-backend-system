using DAL.Entities;
using DAL.Interfaces;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace LOGIC.SettingsLogic
{
    public class RolesAbilitiesLogic
    {
        private IRolesAbilities rolesAbilities= new DAL.Functions.RolesAttributesFunctions();

        public async Task<DAL.Entities.RolesAbilities> AddRolesAbilities(int roleId, int abilitiesID)
        {
            try
            {
                var result = await rolesAbilities.AddRolesAbilities(roleId, abilitiesID);
                if (result.RolesId > 0)
                {
                    return result;
                }
                else
                {
                    throw new Exception("Adding role abilities failed");
                }
            }
            catch (Exception error)
            {
                throw new Exception(error.Message);
            }
        }

        public async Task<DAL.Entities.RolesAbilities> DeleteRolesAbilites(int roleId, int abilitiesID)
        {
            try
            {
                var result = await rolesAbilities.DeleteRolesAbilites(roleId, abilitiesID);
                if (result.RolesId > 0)
                {
                    return result;
                }
                else
                {
                    throw new Exception("Deleting role abilities failed");
                }
            }
            catch (Exception error)
            {
                throw new Exception(error.Message);
            }
        }

        public async Task<List<DAL.Entities.RolesAbilities>> GetRolesAbilitiesByRoleId(int roleId)
        {
            try
            {
                var result = await rolesAbilities.GetRolesAbilitiesByRoleId(roleId);
 
                return result;
            }
            catch (Exception error)
            {
                throw new Exception(error.Message);
            }
        }

        public async Task<Dictionary<string, List<DAL.Entities.Abilities>>> GetAbilitiesGroupedByModule()
        {
            try
            {
                var result = await rolesAbilities.GetAbilitiesGroupedByModule();
                return result;
            }
            catch (Exception error)
            {
                throw new Exception(error.Message);
            }
        }

        public async Task<List<DAL.Entities.Roles>> GetAllRoles()
        {
            try
            {
                var result = await rolesAbilities.GetAllRoles();
                return result;
            }
            catch (Exception error)
            {
                throw new Exception(error.Message);
            }
        }

        public async Task<List<DAL.Entities.Roles>> ModifyRolesAbilities(List<DAL.Interfaces.RolesAbilitiesDto> rolesAbilitiesDtos)
        {
            try
            {
                var result = await rolesAbilities.ModifyRolesAbilities(rolesAbilitiesDtos);
                return result;
            }
            catch (Exception error)
            {
                throw new Exception(error.Message);
            }
        }   

        public async Task<DAL.Entities.Roles> CreateRole(string roleName)
        {
            try
            {
                var result = await rolesAbilities.CreateRole(roleName);
                if (result != null)
                {
                    return result;
                }
                else
                {
                    throw new Exception("Creating role failed");
                }
            }
            catch (Exception error)
            {
                throw new Exception(error.Message);
            }
        }

        public async Task<DAL.Entities.Roles> DeleteRole(int roleId)
        {
            try
            {
                var result = await rolesAbilities.DeleteRole(roleId);
                if (result != null)
                {
                    return result;
                }
                else
                {
                    throw new Exception("Deleting role failed");
                }
            }
            catch (Exception error)
            {
                throw new Exception(error.Message);
            }
        }

        public async Task<DAL.Entities.Roles> UpdateRole(int roleId, string roleName)
        {
            try
            {
                var result = await rolesAbilities.UpdateRole(roleId, roleName);
                if (result != null)
                {
                    return result;
                }
                else
                {
                    throw new Exception("Updating role failed");
                }
            }
            catch (Exception error)
            {
                throw new Exception(error.Message);
            }
        }
    }
}
