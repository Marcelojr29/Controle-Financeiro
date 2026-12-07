using ControleFinanceiro.Api.Domain.Enums;

namespace ControleFinanceiro.Api.Dtos;

public record TransactionResponse(
    int Id,
    string Description,
    decimal Amount,
    DateOnly Date,
    TransactionType Type,
    int AccountId,
    string AccountName,
    int CategoryId,
    string CategoryName,
    DateTime CreatedAt
);