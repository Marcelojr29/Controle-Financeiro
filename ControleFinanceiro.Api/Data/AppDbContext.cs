using ControleFinanceiro.Api.Domain.Entities;
using ControleFinanceiro.Api.Domain.Enums;
using ControleFinanceiro.Api.Services;
using Microsoft.EntityFrameworkCore;

namespace ControleFinanceiro.Api.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options, ICurrentUserService currentUser) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Transaction> Transactions => Set<Transaction>();
    public DbSet<User> Users => Set<User>();
    private int CurrentUserId => currentUser.UserId;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Account>(e =>
        {
            e.Property(a => a.Name).IsRequired().HasMaxLength(100);
            e.Property(a => a.InitialBalance).HasPrecision(18, 2); // define o decimal do dinheiro com 2 casas. Sem isso o EF avisa e escolhe uma precisão padrão
            e.HasOne(a => a.User)
                .WithMany()
                .HasForeignKey(a => a.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(a => a.UserId == CurrentUserId);
        });

        modelBuilder.Entity<Category>(e =>
        {
            e.Property(c => c.Name).IsRequired().HasMaxLength(100);
            e.HasIndex(c => new { c.UserId, c.Name }).IsUnique(); // nome único por usuário
            e.HasOne(c => c.User)
                .WithMany()
                .HasForeignKey(c => c.UserId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasQueryFilter(c => c.UserId == CurrentUserId);
        });

        modelBuilder.Entity<Transaction>(e =>
        {
            e.Property(t => t.Description).IsRequired().HasMaxLength(200);
            e.Property(t => t.Amount).HasPrecision(18, 2); // define o decimal do dinheiro com 2 casas. Sem isso o EF avisa e escolhe uma precisão padrão
            e.Property(t => t.Type).HasConversion<string>().HasMaxLength(20); // grava "Income" ou "Expense" no banco em vez de 1 ou 2, o que facilita ler a tabela depois.

            e.HasOne(t => t.Account)
                .WithMany(a => a.Transactions)
                .HasForeignKey(t => t.AccountId)
                .OnDelete(DeleteBehavior.Restrict); // impede apagar uma conta ou categoria que tenha transações. É a primeira regra de negócio, imposta pelo próprio banco de dados.

            e.HasOne(t => t.Category)
                .WithMany(c => c.Transactions)
                .HasForeignKey(t => t.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(t => t.Date);

            // Transaction não tem UserId próprio: o dono é o dono da conta.
            e.HasQueryFilter(t => t.Account.UserId == CurrentUserId);
        });

        modelBuilder.Entity<User>(e =>
        {
           e.Property(u => u.Name).IsRequired().HasMaxLength(100);
           e.Property(u => u.Email).IsRequired().HasMaxLength(200);
           e.Property(u => u.PasswordHash).IsRequired().HasMaxLength(500);
           e.HasIndex(u => u.Email).IsUnique();
        });
    }
}