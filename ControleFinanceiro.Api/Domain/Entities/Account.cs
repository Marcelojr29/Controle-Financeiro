namespace ControleFinanceiro.Api.Domain.Entities;

public class Account
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public User User {get; set; } = null!;
    public string Name { get; set; } = string.Empty;
    public decimal InitialBalance { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public List<Transaction> Transactions { get; set; } = [];
}