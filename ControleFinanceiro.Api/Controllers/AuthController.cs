using ControleFinanceiro.Api.Dtos;
using ControleFinanceiro.Api.Extensions;
using ControleFinanceiro.Api.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ControleFinanceiro.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(IAuthService service) : ControllerBase
{
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<AuthResponse>> Register(RegisterRequest request)
    {
        var response = await service.RegisterAsync(request);
        return CreatedAtAction(nameof(Me), response);
    }

    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login(LoginRequest request) =>
        Ok(await service.LoginAsync(request));
    
    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<UserResponse>> Me() =>
        Ok(await service.GetByIdAsync(User.GetUserId()));
}