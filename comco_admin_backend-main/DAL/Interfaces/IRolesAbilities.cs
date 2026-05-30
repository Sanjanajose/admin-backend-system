using DAL.Entities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Interfaces
{

    public class RolesAbilitiesDto
    {
        public int roleId { get; set; }
        public int abilitiesId { get; set; }
    }
    public interface IRolesAbilities
    {
        Task<RolesAbilities> AddRolesAbilities(int roleId, int abilitiesID);

        Task<RolesAbilities> DeleteRolesAbilites(int roleId, int abilitiesID);

        Task<List<RolesAbilities>> GetRolesAbilitiesByRoleId(int roleId);

        Task<Dictionary<string, List<Abilities>>> GetAbilitiesGroupedByModule();

        Task<List<Roles>> GetAllRoles();

        Task<List<Roles>> ModifyRolesAbilities(List<RolesAbilitiesDto> rolesAbilitiesDtos);

        Task<Roles> CreateRole(string roleName);

        Task<Roles> DeleteRole(int roleId);

        Task<Roles> UpdateRole(int roleId, string roleName);
    }
}
