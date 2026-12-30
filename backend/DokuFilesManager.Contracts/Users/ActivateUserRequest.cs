using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Contracts.Users;

public class ActivateUserRequest
{
    [Required(ErrorMessage = "Activation token is required")]
    [MinLength(10, ErrorMessage = "Invalid token format")]
    public string Token { get; set; } = default!;
    public string Password { get; set; } = default!;
    public string ConfirmPassword { get; set; } = default!;

    public string DisplayName { get; set; } = default!;
}