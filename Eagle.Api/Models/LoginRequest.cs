using System.ComponentModel.DataAnnotations;

namespace Eagle.Api.Models;

public sealed class LoginRequest
{
    [Required]
    public string PhoneNumber { get; set; } = string.Empty;

    [Required]
    public string Mpin { get; set; } = string.Empty;
}
