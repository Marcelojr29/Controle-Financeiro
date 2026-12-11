using System.ComponentModel.DataAnnotations;
using ControleFinanceiro.Api.Domain.Enums;
using Microsoft.AspNetCore.Razor.Hosting;

namespace ControleFinanceiro.Api.Dtos;

public class TransactionFilter : IValidatableObject // serve para regras que envolvem mais de um campo que as annotations não cobrem.
{
    public int? AccountId { get; set; }
    public int? CategoryId { get; set; }

    [EnumDataType(typeof(TransactionType), ErrorMessage = "Tipo inválido. Use Income ou Expense.")]
    public TransactionType? Type { get; set; }

    [EnumDataType(typeof(TransactionSortBy), ErrorMessage = "Ordenação inválida. Use Date ou Amount.")]
    public TransactionSortBy SortBy { get; set; } = TransactionSortBy.Date;

    public bool Descending { get; set; } = true;

    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }

    [StringLength(100, ErrorMessage = "A busca deve ter no máximo 100 caracteres")]
    public string? Search { get; set; }

    [Range(1, 10_000, ErrorMessage = "A página deve estar entre 1 e 10000.")]
    public int Page { get; set; } = 1;

    [Range(1, 100, ErrorMessage = "O tamanho da página deve estar entre 1 e 100.")]
    public int PageSize { get; set; } = 20;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartDate.HasValue && EndDate.HasValue && StartDate > EndDate)
        {
            yield return new ValidationResult(
                "A data inicial não pode ser maior que a data final.",
                new[] { nameof(StartDate), nameof(EndDate) }
            );
        }
    }
}