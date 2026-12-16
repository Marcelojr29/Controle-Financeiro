using System.Linq.Expressions;
using ControleFinanceiro.Api.Data;
using ControleFinanceiro.Api.Domain.Entities;
using ControleFinanceiro.Api.Domain.Enums;
using ControleFinanceiro.Api.Dtos;
using ControleFinanceiro.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ControleFinanceiro.Api.Services;

public class AccountService(AppDbContext db, ICurrentUserService currentUser) : IAccountService
{
    // Expression e não Func, para que o EF consiga traduzir para SQL e não traga todas as transações para a memória.
    private static readonly Expression<Func<Account, AccountResponse>> ToResponse = a => 
        new AccountResponse(
            a.Id,
            a.Name,
            a.InitialBalance,
            a.InitialBalance 
                + a.Transactions.Where(t => t.Type == TransactionType.Income).Sum(t => t.Amount) 
                - a.Transactions.Where(t => t.Type == TransactionType.Expense).Sum(t => t.Amount), 
            a.CreatedAt); // Sum sobre uma coleção vazia devolve 0 para decimal, e o EF gera o COALESCE no SQL.
    
    public async Task<List<AccountResponse>> GetAllAsync() =>
        await OwnAccounts
            .AsNoTracking()
            .OrderBy(a => a.Name)
            .Select(ToResponse)
            .ToListAsync();
    
    public async Task<AccountResponse> GetByIdAsync(int id)
    {
        var account = await OwnAccounts
            .AsNoTracking()
            .Where(a => a.Id == id)
            .Select(ToResponse)
            .FirstOrDefaultAsync();

        return account ?? throw new NotFoundException($"Conta {id} não encontrada.");
    }

    public async Task<AccountResponse> CreateAsync(CreateAccountRequest request)
    {
        var account = new Account
        {
            Name = request.Name.Trim(),
            InitialBalance = request.InitialBalance,
            UserId = currentUser.UserId
        };

        db.Accounts.Add(account);
        await db.SaveChangesAsync();

        return await GetByIdAsync(account.Id);
    }

    public async Task<AccountResponse> UpdateAsync(int id, UpdateAccountRequest request)
    {
        var account = await FindOrThrowAsync(id);
        account.Name = request.Name.Trim();
        await db.SaveChangesAsync();

        return await GetByIdAsync(account.Id);
    }

    public async Task DeleteAsync(int id)
    {
        var account = await FindOrThrowAsync(id);

        if (await db.Transactions.AnyAsync(t => t.AccountId == id))
            throw new ConflictException("Não é possível excluir uma conta que possui transações.");
        
        db.Accounts.Remove(account);
        await db.SaveChangesAsync();
    }

    private async Task<Account> FindOrThrowAsync(int id) =>
        await OwnAccounts.FirstOrDefaultAsync(a => a.Id == id) 
            ?? throw new NotFoundException($"Conta {id} não encontrada.");
    
    private IQueryable<Account> OwnAccounts =>
        db.Accounts.Where(a => a.UserId == currentUser.UserId);
}