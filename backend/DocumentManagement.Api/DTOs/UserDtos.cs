using System.ComponentModel.DataAnnotations;

namespace DocumentManagement.Api.DTOs;

public record CreateUserRequest(
    [Required, StringLength(150)] string FullName,
    [Required, EmailAddress] string Email,
    [Required] string Password,
    [Required] string Role);

public record ChangeRoleRequest([Required] string Role);
