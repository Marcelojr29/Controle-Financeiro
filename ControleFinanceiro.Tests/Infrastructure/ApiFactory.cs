using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using ControleFinanceiro.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace ControleFinanceiro.Tests.Infrastructure;

public class ApiFactory : WebApplicationFactory<Program>
{
    private const string DefaultConnection =
        @"Server=(localdb)\MSSQLLocalDB;Database=ControleFinanceiroTests;Trusted_Connection=True;TrustServerCertificate=True";
    
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.UseSetting("ConnectionStrings:DefaultConnection",
            Environment.GetEnvironmentVariable("TEST_DB_CONNECTION") ?? DefaultConnection);

        builder.UseSetting("Jwt:Key", "chave-usada-apenas-nos-tests-automatizados-0123456789");
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var databaseName = db.Database.GetDbConnection().Database;
        if (!databaseName.Contains("Test", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Recusando apagar o banco '{databaseName}': o nome precisa conter 'Test'.");
        
        db.Database.EnsureDeleted();
        db.Database.Migrate();

        return host;
    }

    public async Task<HttpClient> CreateAuthenticatedClientAsync()
    {
        var client = CreateClient();
        var email = $"{Guid.NewGuid():N}@teste.com";
        const string password = "Senha1234";

        var register = await client.PostAsJsonAsync("/api/auth/register",
            new { name = "Usuário Teste", email, password });
        register.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        login.EnsureSuccessStatusCode();

        var body = await login.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("accessToken").GetString();
        
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }
}