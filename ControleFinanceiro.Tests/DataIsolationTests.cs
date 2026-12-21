using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using ControleFinanceiro.Api.Dtos;
using ControleFinanceiro.Tests.Infrastructure;

namespace ControleFinanceiro.Tests;

[Collection("Api")]
public class DataIsolationTests(ApiFactory factory)
{
    [Fact]
    public async Task NewUser_DoesNotSeeDataFromOtherUsers()
    {
        // Arrange: o usuário A tem conta, categoria e transação
        var userA = await factory.CreateAuthenticatedClientAsync();
        var account = await userA.CreateAccountAsync();
        var category = await userA.CreateCategoryAsync();
        await userA.CreateTransactionAsync(account.Id, category.Id, 100m, "Expense");

        // Act: o usuário B lista tudo
        var userB = await factory.CreateAuthenticatedClientAsync();
        var accounts = await userB.GetFromJsonAsync<List<AccountResponse>>("/api/accounts", TestJson.Options);
        var categories = await userB.GetFromJsonAsync<List<CategoryResponse>>("/api/categories", TestJson.Options);
        var transactions = await userB.GetFromJsonAsync<JsonElement>("/api/transactions", TestJson.Options);

        // Assert
        Assert.Empty(accounts!);
        Assert.Empty(categories!);
        // Confira no Scalar o nome real da propriedade do total no PagedResult e ajuste se for diferente.
        Assert.Equal(0, transactions.GetProperty("totalCount").GetInt32());
    }

        [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task OtherUsersTransaction_ReturnsNotFound_AndStaysUntouched(string method)
    {
        var userA = await factory.CreateAuthenticatedClientAsync();
        var account = await userA.CreateAccountAsync();
        var category = await userA.CreateCategoryAsync();
        var transaction = await userA.CreateTransactionAsync(account.Id, category.Id, 50m, "Expense");

        var userB = await factory.CreateAuthenticatedClientAsync();

        var request = new HttpRequestMessage(new HttpMethod(method), $"/api/transactions/{transaction.Id}");
        if (method == "PUT")
            request.Content = JsonContent.Create(new
            {
                description = "Invadida",
                amount = 1m,
                date = DateOnly.FromDateTime(DateTime.Today),
                type = "Expense",
                accountId = account.Id,
                categoryId = category.Id
            });

        var response = await userB.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        // A transação do A continua existindo e intacta
        var stillThere = await userA.GetFromJsonAsync<TransactionResponse>(
            $"/api/transactions/{transaction.Id}", TestJson.Options);
        Assert.Equal(50m, stillThere!.Amount);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    public async Task OtherUsersAccount_ReturnsNotFound_AndStaysUntouched(string method)
    {
        var userA = await factory.CreateAuthenticatedClientAsync();
        var account = await userA.CreateAccountAsync(name: "Conta da A");
        var userB = await factory.CreateAuthenticatedClientAsync();

        var request = new HttpRequestMessage(new HttpMethod(method), $"/api/accounts/{account.Id}");
        if (method == "PUT")
            request.Content = JsonContent.Create(new { name = "Invadida" });
        
        var response = await userB.SendAsync(request);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        var stillThere = await userA.GetFromJsonAsync<AccountResponse>($"/api/accounts/{account.Id}", TestJson.Options);
        Assert.Equal("Conta da A", stillThere!.Name);
    }

    [Fact]
    public async Task CreateTransaction_WithOtherUsersAccount_ReturnsUnprocessableEntity()
    {
        var userA = await factory.CreateAuthenticatedClientAsync();
        var accountOfA = await userA.CreateAccountAsync();

        var userB = await factory.CreateAuthenticatedClientAsync();
        var categoryOfB = await userB.CreateCategoryAsync();

        var response = await userB.PostTransactionAsync(accountOfA.Id, categoryOfB.Id, 10m, "Income");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task CreateTransaction_WithOtherUsersCategory_ReturnsUnprocessableEntity()
    {
        var userA = await factory.CreateAuthenticatedClientAsync();
        var categoryOfA = await userA.CreateCategoryAsync();

        var userB = await factory.CreateAuthenticatedClientAsync();
        var accountOfB = await userB.CreateAccountAsync();

        var response = await userB.PostTransactionAsync(accountOfB.Id, categoryOfA.Id, 10m, "Income");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
    }

    [Fact]
    public async Task MonthlySummary_IgnoresOtherUsersTransactions()
    {
        var userA = await factory.CreateAuthenticatedClientAsync();
        var account = await userA.CreateAccountAsync(initialBalance: 0m);
        var category = await userA.CreateCategoryAsync();
        await userA.CreateTransactionAsync(account.Id, category.Id, 500m, "Income");

        var userB = await factory.CreateAuthenticatedClientAsync();
        var today = DateTime.Today;
        var summary = await userB.GetFromJsonAsync<MonthlySummaryResponse>(
            $"/api/reports/monthly-summary?year={today.Year}&month={today.Month}", TestJson.Options);

        // Se o nome das propriedades for diferente no seu record, o compilador aponta: ajuste.
        Assert.Equal(0m, summary!.TotalIncome);
        Assert.Equal(0m, summary.TotalExpense);
    }

    [Fact]
    public async Task MonthlySummary_WithOtherUsersAccountId_ReturnsNotFound()
    {
        var userA = await factory.CreateAuthenticatedClientAsync();
        var account = await userA.CreateAccountAsync();

        var userB = await factory.CreateAuthenticatedClientAsync();
        var today = DateTime.Today;
        var response = await userB.GetAsync(
            $"/api/reports/monthly-summary?year={today.Year}&month={today.Month}&accountId={account.Id}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task CategoryName_CanBeUsedByDifferentUsers_ButNotTwiceByTheSameUser()
    {
        var userA = await factory.CreateAuthenticatedClientAsync();
        var userB = await factory.CreateAuthenticatedClientAsync();

        var firstOfA = await userA.PostAsJsonAsync("/api/categories", new { name = "Mercado" });
        var firstOfB = await userB.PostAsJsonAsync("/api/categories", new { name = "Mercado" });
        var duplicateOfA = await userA.PostAsJsonAsync("/api/categories", new { name = "Mercado" });

        Assert.True(firstOfA.IsSuccessStatusCode);
        Assert.True(firstOfB.IsSuccessStatusCode);
        Assert.Equal(HttpStatusCode.Conflict, duplicateOfA.StatusCode);
    }
}