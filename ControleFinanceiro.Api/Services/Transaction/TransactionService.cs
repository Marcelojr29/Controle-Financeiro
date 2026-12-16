// using System.Data.Common;
using System.Linq.Expressions;
using ControleFinanceiro.Api.Data;
using ControleFinanceiro.Api.Domain.Entities;
using ControleFinanceiro.Api.Domain.Enums;
using ControleFinanceiro.Api.Dtos;
using ControleFinanceiro.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ControleFinanceiro.Api.Services;

public class TransactionService(
    AppDbContext db, 
    IAccountService accountService, 
    ILogger<TransactionService> logger, 
    ICurrentUserService currentUser) : ITransactionService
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
    
    public async Task<PagedResult<TransactionResponse>> GetPagedAsync(TransactionFilter filter)
    {
        var query = OwnTransactions.AsNoTracking();

        if (filter.AccountId.HasValue)
            query = query.Where(t => t.AccountId == filter.AccountId.Value);
        
        if (filter.CategoryId.HasValue)
            query = query.Where(t => t.CategoryId == filter.CategoryId.Value);
        
        if (filter.Type.HasValue)
            query = query.Where(t => t.Type == filter.Type.Value);
        
        if (filter.StartDate.HasValue)
            query = query.Where(t => t.Date >= filter.StartDate.Value);
        
        if (filter.EndDate.HasValue)
            query = query.Where(t => t.Date <= filter.EndDate.Value);
        
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(t => t.Description.Contains(term));
        }

        var totalCount = await query.CountAsync();

        IOrderedQueryable<Transaction> orderedQuery = (filter.SortBy, filter.Descending) switch
        {
            (TransactionSortBy.Amount, true) => query.OrderByDescending(t => t.Amount),
            (TransactionSortBy.Amount, false) => query.OrderBy(t => t.Amount),
            (TransactionSortBy.Date, true) => query.OrderByDescending(t => t.Date),
            (TransactionSortBy.Date, false) => query.OrderBy(t => t.Date),
            _ => query.OrderByDescending(t => t.Date)
        };

        var items = await orderedQuery
            .ThenByDescending(t => t.Id)
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .Select(ToResponse).ToListAsync();
        
        return new PagedResult<TransactionResponse>(items, filter.Page, filter.PageSize, totalCount);
    }
    
    public async Task<TransactionResponse> GetByIdAsync(int id)
    {
        var transaction = await OwnTransactions
            .AsNoTracking()
            .Where(t => t.Id == id)
            .Select(ToResponse)
            .FirstOrDefaultAsync();

        return transaction ?? throw new NotFoundException($"Transação {id} não encontrada.");
    }

    public async Task<TransactionResponse> CreateAsync(TransactionRequest request)
    {
        await EnsureReferencesExistAsync(request.AccountId, request.CategoryId);

        await using var dbTransaction = await db.Database.BeginTransactionAsync();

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

        await EnsureBalancesAreNotNegativeAsync(transaction.AccountId);
        await dbTransaction.CommitAsync();

        logger.LogInformation(
            "Transação {TransactionId} criada: {Type} de {Amount} na conta {AccountId}",
            transaction.Id, transaction.Type, transaction.Amount, transaction.AccountId
        );

        return await GetByIdAsync(transaction.Id);
    }

    public async Task<TransactionResponse> UpdateAsync(int id, TransactionRequest request)
    {
        var transaction = await FindOrThrowAsync(id);
        await EnsureReferencesExistAsync(request.AccountId, request.CategoryId);

        var oldAccountId = transaction.AccountId;

        await using var dbTransaction = await db.Database.BeginTransactionAsync();

        transaction.Description = request.Description.Trim();
        transaction.Amount = request.Amount;
        transaction.Date = request.Date!.Value;
        transaction.Type = request.Type;
        transaction.AccountId = request.AccountId;
        transaction.CategoryId = request.CategoryId;

        await db.SaveChangesAsync();

        // A conta antiga e a nova podem ser diferentes: as duas podem continuar positivas
        await EnsureBalancesAreNotNegativeAsync(oldAccountId, transaction.AccountId);
        await dbTransaction.CommitAsync();

        logger.LogInformation(
            "Transação {TransactionId} atualizada", id
        );

        return await GetByIdAsync(id);
    }

    public async Task DeleteAsync(int id)
    {
        var transaction = await FindOrThrowAsync(id);

        await using var dbTransaction = await db.Database.BeginTransactionAsync();

        db.Transactions.Remove(transaction);
        await db.SaveChangesAsync();

        await EnsureBalancesAreNotNegativeAsync(transaction.AccountId);
        await dbTransaction.CommitAsync();

        logger.LogInformation(
            "Transação {TransactionId} excluída da conta {AccountId}",
            id, transaction.AccountId
        );
    }

    private async Task<Transaction> FindOrThrowAsync(int id) =>
        await OwnTransactions.FirstOrDefaultAsync(t => t.Id == id)
            ?? throw new NotFoundException($"Transação {id} não encontrada");
    
    private async Task EnsureReferencesExistAsync(int accountId, int categoryId)
    {
        var userId = currentUser.UserId;
        if (!await db.Accounts.AnyAsync(a => a.Id == accountId && a.UserId == userId))
            throw new BusinessRuleException($"A conta {accountId} não existe.");
        
        if (!await db.Categories.AnyAsync(c => c.Id == categoryId && c.UserId == userId))
            throw new BusinessRuleException($"A categoria {categoryId} não existe.");
    }

    private async Task EnsureBalancesAreNotNegativeAsync(params int[] accountIds)
    {
        foreach (var accountId in accountIds.Distinct())
        {
            var account = await accountService.GetByIdAsync(accountId);

            if (account.CurrentBalance < 0)
            {
                logger.LogWarning(
                    "Operação bloqueada: conta {AccountId} ficaria com saldo {Balance}", accountId, account.CurrentBalance
                );
                
                throw new BusinessRuleException($"A operação deixaria a conta '{account.Name}' com saldo negativo.");
            }
        }
    }

    private IQueryable<Transaction> OwnTransactions =>
        db.Transactions.Where(t => t.Account.UserId == currentUser.UserId);
}