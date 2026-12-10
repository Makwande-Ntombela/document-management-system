using DocumentManagement.Api.DTOs;
using DocumentManagement.Api.Models;
using DocumentManagement.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace DocumentManagement.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    UserManager<ApplicationUser> userManager,
    TokenService tokenService) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginRequest request)
    {
        var user = await userManager.FindByEmailAsync(request.Email);

        if (user is null || await userManager.IsLockedOutAsync(user))
        {
            return Failed();
        }

        if (!await userManager.CheckPasswordAsync(user, request.Password))
        {
            await userManager.AccessFailedAsync(user);
            return Failed();
        }

        await userManager.ResetAccessFailedCountAsync(user);

        var roles = await userManager.GetRolesAsync(user);
        var (token, expiresAt) = tokenService.CreateToken(user, roles);

        return Ok(new LoginResponse(token, expiresAt, ToDto(user, roles)));
    }

    [HttpGet("me")]
    public async Task<IActionResult> Me()
    {
        var user = await userManager.FindByIdAsync(User.FindFirst("sub")!.Value);

        if (user is null)
        {
            return Unauthorized();
        }

        return Ok(ToDto(user, await userManager.GetRolesAsync(user)));
    }

    [Authorize(Roles = Roles.Admin)]
    [HttpGet("admin-check")]
    public IActionResult AdminCheck() => Ok(new { message = "You are an Admin." });

    private IActionResult Failed() =>
        Unauthorized(new { message = "Invalid email or password, or the account is temporarily locked." });

    private static UserDto ToDto(ApplicationUser user, IList<string> roles) =>
        new(user.Id, user.Email!, user.FullName, roles);
}