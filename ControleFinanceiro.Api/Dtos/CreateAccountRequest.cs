using System.ComponentModel.DataAnnotations;

namespace ControleFinanceiro.Api.Dtos;

public class CreateAccountRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 100 caracteres.")]
    public string Name { get; set; } = string.Empty;

    [Range(0, 1_000_000_000, ErrorMessage = "O saldo inicial deve ser zero ou um valor positivo.")]
    public decimal InitialBalance { get; set; }
}