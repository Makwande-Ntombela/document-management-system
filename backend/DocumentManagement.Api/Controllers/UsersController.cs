using DocumentManagement.Api.Data;
using DocumentManagement.Api.DTOs;
using DocumentManagement.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DocumentManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.Admin)]
public class UsersController(
    UserManager<ApplicationUser> userManager,
    ApplicationDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var users = await userManager.Users.OrderBy(u => u.Email).ToListAsync();
        var result = new List<UserDto>();

        foreach (var user in users)
        {
            result.Add(new UserDto(user.Id, user.Email!, user.FullName,
                await userManager.GetRolesAsync(user)));
        }

        return Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateUserRequest request)
    {
        if (!Roles.All.Contains(request.Role))
        {
            return BadRequest(new { message = "Unknown role." });
        }

        var user = new ApplicationUser
        {
            UserName = request.Email,
            Email = request.Email,
            EmailConfirmed = true,
            FullName = request.FullName
        };

        var result = await userManager.CreateAsync(user, request.Password);

        if (!result.Succeeded)
        {
            return BadRequest(new
            {
                message = string.Join(" ", result.Errors.Select(e => e.Description))
            });
        }

        await userManager.AddToRoleAsync(user, request.Role);
        await Audit("UserCreated", $"{user.Email} created as {request.Role}");

        return Ok(new UserDto(user.Id, user.Email!, user.FullName, [request.Role]));
    }

    [HttpPut("{id}/role")]
    public async Task<IActionResult> ChangeRole(string id, ChangeRoleRequest request)
    {
        if (!Roles.All.Contains(request.Role))
        {
            return BadRequest(new { message = "Unknown role." });
        }

        if (id == User.FindFirst("sub")?.Value)
        {
            return BadRequest(new { message = "You cannot change your own role." });
        }

        var user = await userManager.FindByIdAsync(id);

        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        var oldRoles = await userManager.GetRolesAsync(user);
        await userManager.RemoveFromRolesAsync(user, oldRoles);
        await userManager.AddToRoleAsync(user, request.Role);
        await userManager.UpdateSecurityStampAsync(user);

        await Audit("RoleChanged",
            $"{user.Email}: {string.Join(", ", oldRoles)} to {request.Role}");

        return NoContent();
    }

    private async Task Audit(string action, string details)
    {
        db.AuditLogs.Add(new AuditLog
        {
            UserId = User.FindFirst("sub")?.Value,
            Action = action,
            Details = details
        });

        await db.SaveChangesAsync();
    }
}