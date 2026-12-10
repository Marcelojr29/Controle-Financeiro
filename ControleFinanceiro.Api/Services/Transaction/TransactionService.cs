using System.Data.Common;
using System.Linq.Expressions;
using ControleFinanceiro.Api.Data;
using ControleFinanceiro.Api.Domain.Entities;
using ControleFinanceiro.Api.Dtos;
using ControleFinanceiro.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ControleFinanceiro.Api.Services;

public class TransactionService(AppDbContext db) : ITransactionService
{
    private static readonly Expression<Func<Transaction, TransactionResponse>> ToResponse = t =>
        new TransactionResponse(
            t.Id,
            t.Description,
            t.Amount,
            t.Date,
            t.Type,
            t.AccountId,
            t.Account.Name,
            t.CategoryId,
            t.Category.Name,
            t.CreatedAt
        );
    
    public async Task<List<TransactionResponse>> GetAllAsync() =>
        await db.Transactions
            .AsNoTracking()
            .OrderByDescending(t => t.Date)
            .ThenByDescending(t => t.Id)
            .Select(ToResponse)
            .ToListAsync();
    
    public async Task<TransactionResponse> GetByIdAsync(int id)
    {
        var transaction = await db.Transactions
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(ToResponse)
            .FirstOrDefaultAsync();

        return transaction ?? throw new NotFoundException($"Transação {id} não encontrada.");
    }

    public async Task<TransactionResponse> CreateAsync(TransactionRequest request)
    {
        await EnsureReferencesExistAsync(request.AccountId, request.CategoryId);

        var transaction = new Transaction
        {
            Description = request.Description.Trim(),
            Amount = request.Amount,
            Date = request.Date!.Value,
            Type = request.Type,
            AccountId = request.AccountId,
            CategoryId = request.CategoryId
        };

        db.Transactions.Add(transaction);
        await db.SaveChangesAsync();

        return await GetByIdAsync(transaction.Id);
    }

    public async Task<TransactionResponse> UpdateAsync(int id, TransactionRequest request)
    {
        var transaction = await FindOrThrowAsync(id);
        await EnsureReferencesExistAsync(request.AccountId, request.CategoryId);

        transaction.Description = request.Description.Trim();
        transaction.Amount = request.Amount;
        transaction.Date = request.Date!.Value;
        transaction.Type = request.Type;
        transaction.AccountId = request.AccountId;
        transaction.CategoryId = request.CategoryId;

        await db.SaveChangesAsync();

        return await GetByIdAsync(id);
    }

    public async Task DeleteAsync(int id)
    {
        var transaction = await FindOrThrowAsync(id);
        db.Transactions.Remove(transaction);
        await db.SaveChangesAsync();
    }

    private async Task<Transaction> FindOrThrowAsync(int id) =>
        await db.Transactions.FindAsync(id) ?? throw new NotFoundException($"Transação {id} não encontrada.");
    
    private async Task EnsureReferencesExistAsync(int accountId, int categoryId)
    {
        if (!await db.Accounts.AnyAsync(a => a.Id == accountId))
            throw new BusinessRuleException($"A conta {accountId} não existe.");
        
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId))
            throw new BusinessRuleException($"A categoria {categoryId} não existe.");
    }
}