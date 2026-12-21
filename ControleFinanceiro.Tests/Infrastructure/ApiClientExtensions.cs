using System.Net.Http.Json;
using ControleFinanceiro.Api.Dtos;

namespace ControleFinanceiro.Tests.Infrastructure;

public static class ApiClientExtensions
{
    public static async Task<AccountResponse> CreateAccountAsync(
        this HttpClient client, string name = "Conta Corrente", decimal initialBalance = 1000m)
    {
        var response = await client.PostAsJsonAsync("/api/accounts", new { name, initialBalance }, TestJson.Options);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AccountResponse>(TestJson.Options))!;
    }

    public static async Task<CategoryResponse> CreateCategoryAsync(this HttpClient client, string? name = null)
    {
        name ??= $"Categoria {Guid.NewGuid():N}";
        var response = await client.PostAsJsonAsync("/api/categories", new { name }, TestJson.Options);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<CategoryResponse>(TestJson.Options))!;
    }

    public static Task<HttpResponseMessage> PostTransactionAsync(
        this HttpClient client, int accountId, int categoryId, decimal amount, string type) =>
        client.PostAsJsonAsync("/api/transactions", new
        {
           description = "Transação de teste",
           amount,
           date = DateOnly.FromDateTime(DateTime.Today),
           type,
           accountId,
           categoryId 
        }, TestJson.Options);
    
    public static async Task<TransactionResponse> CreateTransactionAsync(
        this HttpClient client, int accountId, int categoryId, decimal amount, string type)
    {
        var response = await client.PostTransactionAsync(accountId, categoryId, amount, type);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TransactionResponse>(TestJson.Options))!;
    }

    public static async Task<decimal> GetBalanceAsync(this HttpClient client, int accountId)
    {
        var account = await client.GetFromJsonAsync<AccountResponse>($"/api/accounts/{accountId}", TestJson.Options);
        return account!.CurrentBalance;
    }
}