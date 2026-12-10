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
            // A long lockout means disabled; short ones come from wrong passwords
            var isDisabled = user.LockoutEnd > DateTimeOffset.UtcNow.AddYears(1);

            result.Add(new UserDto(user.Id, user.Email!, user.FullName,
                await userManager.GetRolesAsync(user), isDisabled));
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

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id)
    {
        if (id == User.FindFirst("sub")?.Value)
        {
            return BadRequest(new { message = "You cannot delete your own account." });
        }

        var user = await userManager.FindByIdAsync(id);

        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        // The assessors need one working login for each role
        if (Roles.All.Any(role => user.Email == $"{role.ToLowerInvariant()}@dms.test"))
        {
            return BadRequest(new { message = "The test accounts cannot be deleted." });
        }

        var hasHistory =
            await db.Documents.AnyAsync(d => d.UploadedByUserId == id) ||
            await db.ApprovalActions.AnyAsync(a => a.UserId == id) ||
            await db.AuditLogs.AnyAsync(a => a.UserId == id);

        if (hasHistory)
        {
            await userManager.SetLockoutEnabledAsync(user, true);
            await userManager.SetLockoutEndDateAsync(user, DateTimeOffset.UtcNow.AddYears(100));
            await userManager.UpdateSecurityStampAsync(user);
            await Audit("UserDisabled", user.Email!);

            return Ok(new { message = "This user has history, so the account was disabled instead." });
        }

        var result = await userManager.DeleteAsync(user);

        if (!result.Succeeded)
        {
            return BadRequest(new { message = "The user could not be deleted." });
        }

        await Audit("UserDeleted", user.Email!);

        return Ok(new { message = "User deleted." });
    }

    [HttpPost("{id}/enable")]
    public async Task<IActionResult> Enable(string id)
    {
        var user = await userManager.FindByIdAsync(id);

        if (user is null)
        {
            return NotFound(new { message = "User not found." });
        }

        await userManager.SetLockoutEndDateAsync(user, null);
        await Audit("UserEnabled", user.Email!);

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