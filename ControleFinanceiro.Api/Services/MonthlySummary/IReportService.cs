using ControleFinanceiro.Api.Dtos;

namespace ControleFinanceiro.Api.Services;

public interface IReportService
{
    Task<MonthlySummaryResponse> GetMonthlySummaryAsync(MonthlySummaryFilter filter);
}