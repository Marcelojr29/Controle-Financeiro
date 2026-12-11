using ControleFinanceiro.Api.Domain.Entities;
using ControleFinanceiro.Api.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ControleFinanceiro.Api.Data;

public static class DevDataSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Transactions.CountAsync() >= 30) return;

        var account = new Account { Name = "Conta de Teste", InitialBalance = 10_000 };

        var salary = await GetOrCreateCategoryAsync(db, "Salário");
        var expenseCategories = new List<Category>();
        foreach (var name in new[] { "Mercado", "Lazer", "Moradia", "Saúde" })
            expenseCategories.Add(await GetOrCreateCategoryAsync(db, name));
        
        var random = new Random(42);
        var today = DateOnly.FromDateTime(DateTime.Today);

        for (var i = 0; i < 60; i++)
        {
            var isIncome = i % 10 == 0;

            db.Transactions.Add(new Transaction
            {
                Description = isIncome ? $"Receita {i}" : $"Despesa {i}",
                Amount = isIncome ? random.Next(2000, 5000) : random.Next(10, 300),
                Date = today.AddDays(-random.Next(0, 90)),
                Type = isIncome ? TransactionType.Income : TransactionType.Expense,
                Account = account,
                Category = isIncome ? salary : expenseCategories[random.Next(expenseCategories.Count)]
            });
        }

        await db.SaveChangesAsync();
    }

    private static async Task<Category> GetOrCreateCategoryAsync(AppDbContext db, string name) =>
        await db.Categories.FirstOrDefaultAsync(c => c.Name == name) ?? new Category { Name = name };
}