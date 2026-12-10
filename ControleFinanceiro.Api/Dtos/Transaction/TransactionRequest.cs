using System.ComponentModel.DataAnnotations;
using ControleFinanceiro.Api.Domain.Enums;

namespace ControleFinanceiro.Api.Dtos;

public class TransactionRequest
{
    [Required(ErrorMessage = "A descrição é obrigatória.")]
    [StringLength(200, MinimumLength = 2, ErrorMessage = "A descrição deve ter entre 2 e 200 caracteres.")]
    public string Description { get; set; } = string.Empty;

    [Range(0.01, 1_000_000_000, ErrorMessage = "O valor deve ser maior que zero.")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "A data é obrigatória.")]
    public DateOnly? Date { get; set; }

    [EnumDataType(typeof(TransactionType), ErrorMessage = "Tipo inválido. Use Income ou Expense.")]
    public TransactionType Type { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Informe uma conta válida.")]
    public int AccountId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Informe uma categoria válida.")]
    public int CategoryId { get; set; }
}