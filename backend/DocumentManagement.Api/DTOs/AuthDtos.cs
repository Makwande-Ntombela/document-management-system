using System.ComponentModel.DataAnnotations;

namespace DocumentManagement.Api.DTOs;

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record UserDto(
    string Id, string Email, string FullName, IList<string> Roles, bool IsDisabled = false);

public record LoginResponse(string Token, DateTime ExpiresAt, UserDto User);