using System.Reflection.Metadata;
using ControleFinanceiro.Api.Domain.Entities;

namespace ControleFinanceiro.Api.Services;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) GenerateToken(User user);
}