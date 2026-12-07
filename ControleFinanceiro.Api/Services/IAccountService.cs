using ControleFinanceiro.Api.Dtos;

namespace ControleFinanceiro.Api.Services;

public interface IAccountService
{
    Task<List<AccountResponse>> GetAllAsync();
    Task<AccountResponse> GetByIdAsync(int id);
    Task<AccountResponse> CreateAsync(CreateAccountRequest request);
    Task<AccountResponse> UpdateAsync(int id, UpdateAccountRequest request);
    Task DeleteAsync(int id);
}