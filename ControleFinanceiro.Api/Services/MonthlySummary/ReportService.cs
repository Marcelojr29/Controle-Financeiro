using ControleFinanceiro.Api.Data;
using ControleFinanceiro.Api.Domain.Enums;
using ControleFinanceiro.Api.Dtos;
using ControleFinanceiro.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ControleFinanceiro.Api.Services;

public class ReportService(AppDbContext db) : IReportService
{
    public async Task<MonthlySummaryResponse> GetMonthlySummaryAsync(MonthlySummaryFilter filter)
    {
        if (filter.AccountId.HasValue && !await db.Accounts.AnyAsync(a => a.Id == filter.AccountId.Value))
            throw new NotFoundException($"Conta {filter.AccountId} não encontrada.");
        
        var start = new DateOnly(filter.Year, filter.Month, 1);
        var end = start.AddMonths(1); // limite exclusivo: dia 1 do mês seguinte

        var query = db.Transactions
            .AsNoTracking()
            .Where(t => t.Date >= start && t.Date < end);
        
        if (filter.AccountId.HasValue)
            query = query.Where(t => t.AccountId == filter.AccountId.Value);
        
        var totals = await query
            .GroupBy(t => new { t.CategoryId, CategoryName = t.Category.Name, t.Type })
            .Select(g => new CategoryTotalResponse(
                g.Key.CategoryId,
                g.Key.CategoryName,
                g.Key.Type,
                g.Sum(t => t.Amount)))
            .ToListAsync();
        
        var totalIncome = totals.Where(x => x.Type == TransactionType.Income).Sum(x => x.Total);
        var totalExpense = totals.Where(x => x.Type == TransactionType.Expense).Sum(x => x.Total);

        return new MonthlySummaryResponse(
            filter.Year,
            filter.Month,
            totalIncome,
            totalExpense,
            totalIncome - totalExpense,
            totals.OrderByDescending(x => x.Total).ToList()
        );
    }
}