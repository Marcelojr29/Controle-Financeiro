using System.Reflection.Metadata;
using ControleFinanceiro.Api.Data;
using ControleFinanceiro.Api.Domain.Entities;
using ControleFinanceiro.Api.Dtos;
using ControleFinanceiro.Api.Exceptions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ControleFinanceiro.Api.Services;

public class AuthService(
    AppDbContext db,
    IPasswordHasher<User> passwordHasher,
    ITokenService tokenService,
    ILogger<AuthService> logger) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(RegisterRequest request)
    {
        var email = NormalizeEmail(request.Email);

        if (await db.Users.AnyAsync(u => u.Email == email))
            throw new ConflictException("Já existe um usuário cadastrado com este e-mail.");
        
        var user = new User { Name = request.Name.Trim(), Email = email };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        logger.LogInformation("Usuário {UserId} cadastrado", user.Id);
        return BuildResponse(user);
    }

    public async Task<AuthResponse> LoginAsync(LoginRequest request)
    {
        var email = NormalizeEmail(request.Email);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        var verification = user is null
            ? PasswordVerificationResult.Failed
            : passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        
        if (user is null || verification == PasswordVerificationResult.Failed)
        {
            logger.LogWarning("Tentativa de login inválida");
            throw new UnauthorizedException("E-mail ou senha inválidos.");
        }

        logger.LogInformation("Usuário {UserId} autenticado", user.Id);
        return BuildResponse(user);
    }

    public async Task<UserResponse> GetByIdAsync(int id)
    {
        var user = await db.Users
            .AsNoTracking()
            .Where(u => u.Id == id)
            .Select(u => new UserResponse(u.Id, u.Name, u.Email))
            .FirstOrDefaultAsync();
        
        return user ?? throw new NotFoundException($"Usuário {id} não encontrado.");
    }

    private AuthResponse BuildResponse(User user)
    {
        var (token, expiresAt) = tokenService.GenerateToken(user);
        return new AuthResponse(token, expiresAt, new UserResponse(user.Id, user.Name, user.Email));
    }

    private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();
}