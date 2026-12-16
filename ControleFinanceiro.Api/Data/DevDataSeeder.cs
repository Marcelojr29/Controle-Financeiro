using ControleFinanceiro.Api.Domain.Entities;
using ControleFinanceiro.Api.Domain.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ControleFinanceiro.Api.Data;

public static class DevDataSeeder
{
    private const string DemoEmail = "demo@exemplo.com";
    private const string DemoPassword = "Senha1234";

    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<User> passwordHasher)
    {
        if (await db.Transactions.IgnoreQueryFilters().CountAsync() >= 30) return;

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == DemoEmail);
        if (user is null)
        {
            user = new User { Name = "Usuário Demo", Email = DemoEmail };
            user.PasswordHash = passwordHasher.HashPassword(user, DemoPassword);
            db.Users.Add(user);
        }

        var account = new Account { Name = "Conta de Teste", InitialBalance = 10_000, User = user };

        var salary = await GetOrCreateCategoryAsync(db, user, "Salário");
        var expenseCategories = new List<Category>();
        foreach (var name in new[] { "Mercado", "Lazer", "Moradia", "Saúde" })
            expenseCategories.Add(await GetOrCreateCategoryAsync(db, user, name));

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

    private static async Task<Category> GetOrCreateCategoryAsync(AppDbContext db, User user, string name) =>
        await db.Categories.IgnoreQueryFilters().FirstOrDefaultAsync(c => c.UserId == user.Id && c.Name == name)
            ?? new Category { Name = name, User = user };
}