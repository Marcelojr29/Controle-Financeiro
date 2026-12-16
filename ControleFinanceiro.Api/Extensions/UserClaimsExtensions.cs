using System.Security.Claims;
using ControleFinanceiro.Api.Exceptions;
using Microsoft.IdentityModel.JsonWebTokens;

namespace ControleFinanceiro.Api.Extensions;

public static class UserClaimsExtensions
{
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var value = principal.FindFirstValue(JwtRegisteredClaimNames.Sub);

        return int.TryParse(value, out var id)
            ? id
            : throw new UnauthorizedException("Token inválido.");
    }
}