using System.ComponentModel.DataAnnotations;

namespace DocumentManagement.Api.DTOs;

public record LoginRequest(
    [Required, EmailAddress] string Email,
    [Required] string Password);

public record UserDto(string Id, string Email, string FullName, IList<string> Roles);

public record LoginResponse(string Token, DateTime ExpiresAt, UserDto User);
