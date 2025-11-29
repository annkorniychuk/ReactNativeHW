using AutoMapper;
using Core.Constants;
using Core.Interfaces;
using Core.Models.Account;
using Domain.Entities.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace MyAPI.Controllers;

[Route("api/[controller]/[action]")]
[ApiController]
public class AccountController : ControllerBase
{
    private readonly IJwtTokenService jwtTokenService;
    private readonly IMapper mapper;
    private readonly IImageService imageService;
    private readonly UserManager<UserEntity> userManager;

    public AccountController(
        IJwtTokenService jwtTokenService,
        IMapper mapper,
        IImageService imageService,
        UserManager<UserEntity> userManager)
    {
        this.jwtTokenService = jwtTokenService;
        this.mapper = mapper;
        this.imageService = imageService;
        this.userManager = userManager;
    }

    // ================= LOGIN =================

    [HttpPost]
    public async Task<IActionResult> Login([FromBody] LoginModel model)
    {
        var user = await userManager.FindByEmailAsync(model.Email);

        if (user != null && await userManager.CheckPasswordAsync(user, model.Password))
        {
            var token = await jwtTokenService.CreateTokenAsync(user);
            return Ok(new { Token = token });
        }

        return Unauthorized("Invalid email or password");
    }

    // ================= REGISTER =================

    [HttpPost]
    public async Task<IActionResult> Register([FromForm] RegisterModel model)
    {
        var user = mapper.Map<UserEntity>(model);

        if (model.ImageFile != null)
            user.Image = await imageService.SaveImageAsync(model.ImageFile);

        // 🔥 ОСЬ ТУТ ВИПРАВЛЕНО
        user.DateRegister = DateTime.UtcNow;

        var result = await userManager.CreateAsync(user, model.Password);

        if (!result.Succeeded)
            return BadRequest(new
            {
                status = 400,
                isValid = false,
                errors = result.Errors
            });

        await userManager.AddToRoleAsync(user, Roles.User);

        var token = await jwtTokenService.CreateTokenAsync(user);
        return Ok(new { Token = token });
    }

    // ================= PROFILE =================

    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var email = User.FindFirstValue(ClaimTypes.Email);
        if (email == null) return Unauthorized();

        var user = await userManager.FindByEmailAsync(email);
        if (user == null) return NotFound();

        var roles = await userManager.GetRolesAsync(user);

        var model = new UserProfileModel
        {
            FullName = $"{user.FirstName} {user.LastName}",
            Email = user.Email!,
            Image = user.Image,
            DateRegister = user.DateRegister.ToLocalTime().ToString("dd.MM.yyyy HH:mm"),
            Roles = roles.ToArray()
        };

        return Ok(model);
    }

    // ================= ADMIN USERS =================

    [Authorize(Roles = Roles.Admin)]
    [HttpGet]
    public IActionResult Users()
    {
        var users = userManager.Users.Select(u => new
        {
            u.Email,
            FullName = u.FirstName + " " + u.LastName,
            u.Image,
            DateRegister = u.DateRegister.ToLocalTime().ToString("dd.MM.yyyy HH:mm")
        });

        return Ok(users);
    }
}
