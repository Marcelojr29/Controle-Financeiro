namespace ControleFinanceiro.Api.Dtos;

public record AccountResponse(
    int Id, 
    string Name, 
    decimal InitialBalance, 
    decimal CurrentBalance, 
    DateTime CreatedAt);