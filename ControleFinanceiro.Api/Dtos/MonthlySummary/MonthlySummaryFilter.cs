using System.ComponentModel.DataAnnotations;

namespace ControleFinanceiro.Api.Dtos;

public class MonthlySummaryFilter
{
    [Range(2000, 2100, ErrorMessage = "Informe um ano entre 2000 e 2100.")]
    public int Year { get; set; }

    [Range(1, 12, ErrorMessage = "Informe um mês entre 1 e 12.")]
    public int Month { get; set; }

    public int? AccountId { get; set; }
}