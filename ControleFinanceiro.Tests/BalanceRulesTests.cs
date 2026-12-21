using System.Net;
using ControleFinanceiro.Tests.Infrastructure;

namespace ControleFinanceiro.Tests;

[Collection("Api")]
public class BalanceRulesTests(ApiFactory factory)
{
    [Fact]
    public async Task Balance_IsInitialBalancePlusIncomeMinusExpense()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var account = await client.CreateAccountAsync(initialBalance: 1000m);
        var category = await client.CreateCategoryAsync();

        await client.CreateTransactionAsync(account.Id, category.Id, 500m, "Income");
        await client.CreateTransactionAsync(account.Id, category.Id, 200m, "Expense");

        Assert.Equal(1300m, await client.GetBalanceAsync(account.Id));
    }

    [Fact]
    public async Task Expense_GreaterThanBalance_IsReject_AndNothingIsSaved()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var account = await client.CreateAccountAsync(initialBalance: 100m);
        var category = await client.CreateCategoryAsync();

        var response = await client.PostTransactionAsync(account.Id, category.Id, 150m, "Expense");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(100m, await client.GetBalanceAsync(account.Id));
    }

    [Fact]
    public async Task DeletingIncome_ThatWouldLeaveNegativeBalance_IsReject()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var account = await client.CreateAccountAsync(initialBalance: 0m);
        var category = await client.CreateCategoryAsync();

        var income = await client.CreateTransactionAsync(account.Id, category.Id, 500m, "Income");
        await client.CreateTransactionAsync(account.Id, category.Id, 300m, "Expense");

        var response = await client.DeleteAsync($"/api/transactions/{income.Id}");

        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        Assert.Equal(200m, await client.GetBalanceAsync(account.Id));
    }

    [Fact]
    public async Task DeleteAccount_WithTransactions_ReturnsConflict()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var account = await client.CreateAccountAsync();
        var category = await client.CreateCategoryAsync();
        await client.CreateTransactionAsync(account.Id, category.Id, 10m, "Income");

        var response = await client.DeleteAsync($"/api/accounts/{account.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task DeleteCategory_WithTransactions_ReturnsConflict()
    {
        var client = await factory.CreateAuthenticatedClientAsync();
        var account = await client.CreateAccountAsync();
        var category = await client.CreateCategoryAsync();
        await client.CreateTransactionAsync(account.Id, category.Id, 10m, "Income");

        var response = await client.DeleteAsync($"/api/categories/{category.Id}");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}