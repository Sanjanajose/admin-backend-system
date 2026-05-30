using DAL.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using LOGIC.SettingsLogic;

namespace COMCOWEBSHOP.Controllers
{

    public class AddRoleDto
    {
        public string Name { get; set; }
    }

    public class UpdateRoleDto
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }

    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class RolesAbilitiesController : ControllerBase
    {
        private readonly RolesAbilitiesLogic rolesAbilitiesLogic;

        public RolesAbilitiesController(RolesAbilitiesLogic _rolesAbilitiesLogic)
        {
            rolesAbilitiesLogic = _rolesAbilitiesLogic;
        }

        [HttpPost("modify-roles-abilities")]
        public async Task<IActionResult> ModifyRolesAbilities(List<RolesAbilitiesDto> rolesAbilities)
        {

            try
            {
                var result = await rolesAbilitiesLogic.ModifyRolesAbilities(rolesAbilities);
                return Ok(result);
            }
            catch (Exception error)
            {
                return BadRequest(error.Message);
            }
        }

        [HttpGet("get-abilities-by-role")]
        public async Task<IActionResult> GetRolesAbilitiesByRoleId(int roleId)
        {
            try
            {
                var result = await rolesAbilitiesLogic.GetRolesAbilitiesByRoleId(roleId);
                return Ok(result);
            }
            catch (Exception error)
            {
                return BadRequest(error.Message);
            }
        }

        [HttpGet("get-modules-abilities")]
        public async Task<IActionResult> GetAbilitiesGroupedByModule()
        {
            try
            {
                var result = await rolesAbilitiesLogic.GetAbilitiesGroupedByModule();
                return Ok(result);
            }
            catch (Exception error)
            {
                return BadRequest(error.Message);
            }
        }

        [HttpGet("get-roles")]
        public async Task<IActionResult> GetAllRoles()
        {
            try
            {
                var result = await rolesAbilitiesLogic.GetAllRoles();
                return Ok(result);
            }
            catch (Exception error)
            {
                return BadRequest(error.Message);
            }
        }

        [HttpPost("create-role")]
        public async Task<IActionResult> CreateRole(AddRoleDto role)
        {
            try
            {
                var result = await rolesAbilitiesLogic.CreateRole(role.Name);
                return Ok(result);
            }
            catch (Exception error)
            {
                return BadRequest(error.Message);
            }
        }

        [HttpPut("update-role")]
        public async Task<IActionResult> UpdateRole(UpdateRoleDto role)
        {
            try
            {
                var result = await rolesAbilitiesLogic.UpdateRole(role.Id, role.Name);
                return Ok(result);
            }
            catch (Exception error)
            {
                return BadRequest(error.Message);
            }
        }

        [HttpDelete("delete-role")]
        public async Task<IActionResult> DeleteRole(int roleId)
        {
            try
            {
                var result = await rolesAbilitiesLogic.DeleteRole(roleId);
                return Ok(result);
            }
            catch (Exception error)
            {
                return BadRequest(error.Message);
            }
        }

    }
}
