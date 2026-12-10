using System.ComponentModel.DataAnnotations;

namespace ControleFinanceiro.Api.Dtos;

public class UpdateAccountRequest
{
    [Required(ErrorMessage = "O nome é obrigatório.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "O nome deve ter entre 2 e 100 caracteres.")]
    public string Name { get; set; } = string.Empty;
}