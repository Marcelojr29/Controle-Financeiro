using System.Net;
using System.Net.Http.Json;
using ControleFinanceiro.Tests.Infrastructure;

namespace ControleFinanceiro.Tests;

[Collection("Api")]
public class SecurityTests(ApiFactory factory)
{
    [Theory]
    [InlineData("/api/accounts")]
    [InlineData("/api/categories")]
    [InlineData("/api/transactions")]
    [InlineData("/api/reports/monthly-summary?year=2026&month=1")]
    public async Task ProtectedEndpoints_WithoutToken_ReturnUnauthorized(string url)
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task HealthEndpoints_AreAvailableWithoutToken(string url)
    {
        var client = factory.CreateClient();

        var response = await client.GetAsync(url);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_ReturnsUnauthorized()
    {
        var client = factory.CreateClient();
        var email = $"{Guid.NewGuid():N}@teste.com";
        await client.PostAsJsonAsync("/api/auth/register", new { name = "Usuário Teste", email, password = "Senha1234" });

        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password = "SenhaErrada1" });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}