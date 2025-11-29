using Microsoft.AspNetCore.Http;
namespace Core.Models.Account;

public class RegisterModel
{
    public string FirstName { get; set; } = String.Empty;

    public string LastName { get; set; } = String.Empty;

    public string Email { get; set; } = String.Empty;

    public string Password { get; set; } = String.Empty;
    public IFormFile? ImageFile { get; set; } = null;
}