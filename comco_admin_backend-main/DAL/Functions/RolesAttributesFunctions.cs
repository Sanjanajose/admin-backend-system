using DAL.DataContext;
using DAL.Entities;
using DAL.Interfaces;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DAL.Functions
{
    public class RolesAttributesFunctions : IRolesAbilities
    {
        public  async Task<RolesAbilities> AddRolesAbilities(int roleId, int abilitiesID)
        {
            using var db = new DBContext(DBContext.ops.dboptions);

            RolesAbilities roleAbbilities = new()
            {
                RolesId = roleId,
                AbilitiesId = abilitiesID
            };

            var existingEntry = db.RolesAbilities
                .FirstOrDefault(ra => ra.RolesId == roleId && ra.AbilitiesId == abilitiesID);

            if (existingEntry != null)
            {
                return existingEntry; // Return the existing entry if found
            }

            try
            {
                await db.RolesAbilities.AddAsync(roleAbbilities);
                await db.SaveChangesAsync();
                return roleAbbilities;
            }
            catch (Exception ex)
            {
                // Handle or log the exception as needed
                throw new ApplicationException("An error occurred while adding role abilities.", ex);
            }


        }

        public async Task<RolesAbilities> DeleteRolesAbilites(int roleId, int abilitiesID)
        {
            using var db = new DBContext(DBContext.ops.dboptions);

            try
            {
                var roleAbilities = db.RolesAbilities
                    .FirstOrDefault(ra => ra.RolesId == roleId && ra.AbilitiesId == abilitiesID);

                if (roleAbilities != null)
                {
                    db.RolesAbilities.Remove(roleAbilities);
                    await db.SaveChangesAsync();
                    return roleAbilities;
                }

                throw new KeyNotFoundException("The specified role ability association was not found.");

            }
            catch (Exception ex)
            {
                throw new ApplicationException("An error occurred while deleting role abilities.", ex);
            }
        }

        public async Task<Dictionary<string,List<Abilities>>>GetAbilitiesGroupedByModule()
        {
            using var db = new DBContext(DBContext.ops.dboptions);

            try
            {
                var abilities = await db.Abilities
                    .ToListAsync();

                if (abilities == null)
                {
                    throw new KeyNotFoundException($"No abilities found for module");
                }

                var groupedAbilities = abilities
                    .GroupBy(a => a.Module)
                    .ToDictionary(g => g.Key, g => g.ToList());


                return groupedAbilities;
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);
                throw new ApplicationException("An error occurred while retrieving abilities by module.", ex);
            }

        }

        public async Task<List<Roles>> GetAllRoles()
        {
            using var db = new DBContext(DBContext.ops.dboptions);

            try
                {
                var roles = await db.Roles
                    .Where(r => r.Id != 1)
                    .Include(r => r.RolesAbilities!)
                    .ThenInclude(ra => ra!.Abilities)
                    .ToListAsync();
                return roles;
            }
            catch (Exception ex)
            {
                throw new ApplicationException("An error occurred while retrieving all roles.", ex);
            }
        }

        public async Task<List<RolesAbilities>> GetRolesAbilitiesByRoleId(int roleId)
        {
            using var db = new DBContext(DBContext.ops.dboptions);

            try
            {
                var roleAbilities = await db.RolesAbilities
                    .Where(ra => ra.RolesId == roleId)
                    .Include(ra => ra.Abilities)
                    .ToListAsync();

                if (roleAbilities == null)
                {
                    throw new KeyNotFoundException($"No role abilities found for role ID: {roleId}");
                }

                return roleAbilities;
            }
            catch (Exception ex)
            {
                throw new ApplicationException("An error occurred while retrieving role abilities by role ID.", ex);
            }
        }

        public async Task<List<Roles>> ModifyRolesAbilities(List<RolesAbilitiesDto> roleAbilities)
        {

            using var db = new DBContext(DBContext.ops.dboptions);

            try
            {
                if (!roleAbilities.Any())
                {
                    throw new ArgumentException("The input list of role abilities is empty.");
                }

                var roleIds = roleAbilities.Select(ra => ra.roleId).Distinct().ToList();

                var existing = await db.RolesAbilities
                    .Where(ra => roleIds.Contains(ra.RolesId))
                    .ToListAsync();

                var toDelete = existing
                    .Where(e => !roleAbilities.Any(ra => ra.roleId == e.RolesId && ra.abilitiesId == e.AbilitiesId))
                    .ToList();

                if (toDelete.Any())
                    db.RolesAbilities.RemoveRange(toDelete);


                var toAdd = roleAbilities
                    .Where(ra => !existing.Any(e => e.RolesId == ra.roleId && e.AbilitiesId == ra.abilitiesId))
                    .Select(ra => new RolesAbilities
                    {
                        RolesId = ra.roleId,
                        AbilitiesId = ra.abilitiesId,
                    })
                    .ToList();

                if (toAdd.Any())
                    db.RolesAbilities.AddRange(toAdd);

                await db.SaveChangesAsync();

                return await db.Roles
                    .Where(r => r.Id != 1)
                    .Include(r => r.RolesAbilities!)
                    .ThenInclude(ra => ra!.Abilities)
                    .ToListAsync();

            }
            catch (Exception ex)
            {
                throw new ApplicationException("An error occurred while modifying roles abilities.", ex);
            }
        }

        public async Task<Roles> CreateRole(string roleName)
        {
            using var db = new DBContext(DBContext.ops.dboptions);

            List<Roles> existingRoles = db.Roles
                .Where(r => r.Name == roleName)
                .ToList();

            if (existingRoles.Any())
            {
                throw new ArgumentException("A role with the same name already exists.");
            }

            var newRole = await db.Roles.AddAsync(new Roles
            {
                Name = roleName
            });

            await db.SaveChangesAsync();

            return newRole.Entity;
        }

        public async Task<Roles> UpdateRole(int roleId, string roleName)
        {
            using var db = new DBContext(DBContext.ops.dboptions);

            if (roleId == 1)
            {
                throw new ArgumentException("Forbidden");
            }

            List<Roles> existingRoles = db.Roles
                .Where(r => r.Name == roleName)
                .ToList();

            if (existingRoles.Any())
            {
                throw new ArgumentException("A role with the same name already exists.");
            }

            var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == roleId);
            if (role != null)
            {
                role.Name = roleName;
                await db.SaveChangesAsync();
                return role;
            }

            throw new KeyNotFoundException("Role not found.");
        }

        public async Task<Roles> DeleteRole(int roleId)
        {
            if (roleId == 1)
            {
                throw new ArgumentException("Forbidden");
            }
            using var db = new DBContext(DBContext.ops.dboptions);
   
            var role = await db.Roles.FirstOrDefaultAsync(r => r.Id == roleId);
            if (role != null)
            {
                db.Roles.Remove(role);
                await db.SaveChangesAsync();
                return role;
            }

            throw new KeyNotFoundException("Role not found.");
        }
    }
}
