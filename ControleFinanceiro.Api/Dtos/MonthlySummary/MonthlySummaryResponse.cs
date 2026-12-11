using ControleFinanceiro.Api.Domain.Enums;

namespace ControleFinanceiro.Api.Dtos;

public record CategoryTotalResponse(int CategoryId, string CategoryName, TransactionType Type, decimal Total);

public record MonthlySummaryResponse(
    int Year,
    int Month,
    decimal TotalIncome,
    decimal TotalExpense,
    decimal NetResult,
    List<CategoryTotalResponse> ByCategory
);