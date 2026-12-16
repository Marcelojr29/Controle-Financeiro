using ControleFinanceiro.Api.Data;
using ControleFinanceiro.Api.Domain.Entities;
using ControleFinanceiro.Api.Dtos;
using ControleFinanceiro.Api.Exceptions;
using Microsoft.EntityFrameworkCore;

namespace ControleFinanceiro.Api.Services;

public class CategoryService(AppDbContext db, ICurrentUserService currentUser) : ICategoryService
{
    public async Task<List<CategoryResponse>> GetAllAsync() => 
        await OwnCategories
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new CategoryResponse(c.Id, c.Name))
            .ToListAsync();
    
    public async Task<CategoryResponse> GetByIdAsync(int id)
    {
        var category = await FindOrThrowAsync(id);
        return ToResponse(category);
    }

    public async Task<CategoryResponse> CreateAsync(CategoryRequest request)
    {
        var name = request.Name.Trim();
        await EnsureNameIsUniqueAsync(name);

        var category = new Category { Name = name, UserId = currentUser.UserId };
        db.Categories.Add(category);
        await db.SaveChangesAsync();

        return ToResponse(category);
    }

    public async Task<CategoryResponse> UpdateAsync(int id, CategoryRequest request)
    {
        var category = await FindOrThrowAsync(id);
        var name = request.Name.Trim();
        await EnsureNameIsUniqueAsync(name, ignoreId: id); // evita renomear para uma categoria para o próprio nome atual dê conflito.

        category.Name = name;
        await db.SaveChangesAsync(); // O EF detecta a mudança sozinho e gera o UPDATE.

        return ToResponse(category);
    }

    public async Task DeleteAsync(int id)
    {
        var category = await FindOrThrowAsync(id);

        var hasTransactions = await db.Transactions.AnyAsync(t => t.CategoryId == id);
        if (hasTransactions)
            throw new ConflictException("Não é possível excluir uma categoria que possui transações.");

        db.Categories.Remove(category);
        await db.SaveChangesAsync();
    }

    private async Task<Category> FindOrThrowAsync(int id) =>
        await OwnCategories.FirstOrDefaultAsync(c => c.Id == id)
            ?? throw new NotFoundException($"Categoria {id} não encontrada.");

    private async Task EnsureNameIsUniqueAsync(string name, int? ignoreId = null)
    {
        var exists = await OwnCategories.AnyAsync(c => c.Name == name && c.Id != ignoreId);
        if (exists)
            throw new ConflictException($"Já existe uma categoria com o nome '{name}'.");
    }

    private IQueryable<Category> OwnCategories =>
        db.Categories.Where(c => c.UserId == currentUser.UserId);

    private static CategoryResponse ToResponse(Category c) => new(c.Id, c.Name);
}