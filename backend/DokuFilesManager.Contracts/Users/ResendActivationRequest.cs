using System.ComponentModel.DataAnnotations;

namespace DokuFilesManager.Contracts.Users;

public class ResendActivationRequest
{
    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    public string Email { get; set; } = default!;
}
