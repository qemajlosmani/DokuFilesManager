using System;
using System.Collections.Generic;
using System.Text;

namespace DokuFilesManager.Contracts.Setup;

public class SetupRequest
{
    public string Email { get; set; } = default!;
    public string DisplayName { get; set; } = default!;
    public string Password { get; set; } = default!;
    public string ConfirmPassword { get; set; } = default!;
}