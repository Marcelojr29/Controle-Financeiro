using System.Data.Common;
using System.Linq.Expressions;
using ControleFinanceiro.Api.Data;
using ControleFinanceiro.Api.Domain.Entities;
using ControleFinanceiro.Api.Domain.Enums;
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

        if (request.Type == TransactionType.Expense)
        {
            var saldoAtual = await GetCurrentBalanceAsync(request.AccountId);
            if (saldoAtual - request.Amount < 0)
                throw new BusinessRuleException("Essa despesa deixaria a conta negativa.");
        }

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

        if (request.Type == TransactionType.Expense)
        {
            var saldoAtual = await GetCurrentBalanceAsync(request.AccountId); // Saldo da conta de destino, ignorando o efeito da transação antiga

            if (transaction.AccountId == request.AccountId) // Se a transaçao antiga pertencia à mesma conta, remove o efeito dela
            {
                saldoAtual = transaction.Type == TransactionType.Expense
                    ? saldoAtual + transaction.Amount // devolve a despesa antiga
                    : saldoAtual - transaction.Amount; // remove a receita antiga
            }

            if (saldoAtual - request.Amount < 0)
                throw new BusinessRuleException("Essa despesa deixaria a conta negativa.");
        }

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

    private async Task<decimal> GetCurrentBalanceAsync(int accountId)
    {
        var account = await db.Accounts.FindAsync(accountId)
            ?? throw new BusinessRuleException($"A conta {accountId} não existe.");

        var totalIncome = await db.Transactions
            .Where(t => t.AccountId == accountId && t.Type == TransactionType.Income)
            .SumAsync(t => t.Amount);

        var totalExpense = await db.Transactions
            .Where(t => t.AccountId == accountId && t.Type == TransactionType.Expense)
            .SumAsync(t => t.Amount);
        
        return account.InitialBalance + totalIncome - totalExpense;
    }
}