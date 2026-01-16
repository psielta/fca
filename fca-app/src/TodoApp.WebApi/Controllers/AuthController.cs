using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TodoApp.Application.Common.Interfaces;
using TodoApp.Application.Features.Auth.Commands.Login;
using TodoApp.Application.Features.Auth.Commands.Register;
using TodoApp.Application.Features.Auth.Models;
using TodoApp.Infrastructure.Identity;

namespace TodoApp.WebApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    UserManager<ApplicationUser> userManager,
    IJwtService jwtService) : ControllerBase
{
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterCommand command)
    {
        var existingUser = await userManager.FindByEmailAsync(command.Email);
        if (existingUser != null)
        {
            return BadRequest(new { Message = "Email já está em uso" });
        }

        var user = new ApplicationUser
        {
            UserName = command.Email,
            Email = command.Email,
            FullName = command.FullName,
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(user, command.Password);

        if (!result.Succeeded)
        {
            return BadRequest(new { Errors = result.Errors.Select(e => e.Description) });
        }

        var roles = await userManager.GetRolesAsync(user);
        var token = jwtService.GenerateToken(user.Id, user.Email!, user.FullName, roles);

        return Ok(new AuthResponse(
            token,
            user.Email!,
            user.FullName,
            jwtService.GetExpirationTime()));
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginCommand command)
    {
        var user = await userManager.FindByEmailAsync(command.Email);
        if (user == null)
        {
            return Unauthorized(new { Message = "Credenciais inválidas" });
        }

        var isValidPassword = await userManager.CheckPasswordAsync(user, command.Password);
        if (!isValidPassword)
        {
            return Unauthorized(new { Message = "Credenciais inválidas" });
        }

        var roles = await userManager.GetRolesAsync(user);
        var token = jwtService.GenerateToken(user.Id, user.Email!, user.FullName, roles);

        return Ok(new AuthResponse(
            token,
            user.Email!,
            user.FullName,
            jwtService.GetExpirationTime()));
    }
}
