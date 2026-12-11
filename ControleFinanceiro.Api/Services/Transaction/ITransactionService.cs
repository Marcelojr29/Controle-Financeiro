using ControleFinanceiro.Api.Dtos;

namespace ControleFinanceiro.Api.Services;

public interface ITransactionService
{
    Task<PagedResult<TransactionResponse>> GetPagedAsync(TransactionFilter filter);
    Task<TransactionResponse> GetByIdAsync(int id);
    Task<TransactionResponse> CreateAsync(TransactionRequest request);
    Task<TransactionResponse> UpdateAsync(int id, TransactionRequest request);
    Task DeleteAsync(int id);
}