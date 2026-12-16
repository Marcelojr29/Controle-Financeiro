using ControleFinanceiro.Api.Exceptions;
using ControleFinanceiro.Api.Extensions;

namespace ControleFinanceiro.Api.Services;

public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    public int UserId =>
        httpContextAccessor.HttpContext?.User.GetUserId()
        ?? throw new UnauthorizedException("Usuário não autenticado.");
}