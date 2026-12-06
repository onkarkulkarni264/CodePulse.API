using CodePulse.API.Data;
using CodePulse.API.Models.Domain;
using CodePulse.API.Repositories.Interface;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace CodePulse.API.Repositories.Implementation
{
    public class CategoryRepository : ICategoryRepository
    {
        private readonly ApplicationDbContext _Context;
        public CategoryRepository(ApplicationDbContext Context)
        {
            _Context = Context;
        }

        public async Task<Category> CreateCateGory(Category request)
        {
            await _Context.AddAsync(request);
            await _Context.SaveChangesAsync();
            return request;
        }

        public async Task<IEnumerable<Category>> GetAllCategories(string? SearchText = null, string? SortBy = null, string? SortDirection = null, int? PageSize = null, int? PageNumber = 1)
        {
            var Categories = _Context.Categories.AsQueryable();

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var pattern = $"%{SearchText.Trim()}%";
                Categories = Categories.Where(x => EF.Functions.ILike(x.Name, pattern) || EF.Functions.ILike(x.URLHandle, pattern));
            }
            if (string.Equals(SortBy, "Name", StringComparison.OrdinalIgnoreCase))
            {
                Categories = string.Equals(SortDirection, "asc", StringComparison.OrdinalIgnoreCase) ? Categories.OrderBy(x => x.Name) : Categories.OrderByDescending(x => x.Name);
            }
            else if (string.Equals(SortBy, "URLHandle", StringComparison.OrdinalIgnoreCase))
            {
                Categories = string.Equals(SortDirection, "asc", StringComparison.OrdinalIgnoreCase) ? Categories.OrderBy(x => x.URLHandle) : Categories.OrderByDescending(x => x.URLHandle);
            }
            else
            {
                Categories = Categories.OrderBy(x => x.Name);
            }

            if (PageSize.HasValue && PageSize.Value > 0)
            {
                var page = PageNumber.HasValue && PageNumber.Value > 0 ? PageNumber.Value : 1;
                Categories = Categories.Skip((page - 1) * PageSize.Value).Take(PageSize.Value);
            }

            return await Categories.ToListAsync();
        }

        public async Task<Category?> GetCategoryByID(Guid id)
        {
            return await _Context.Categories.FirstOrDefaultAsync(c => c.Id == id);
        }

        public async Task<Category?> UpdateCategory(Category request)
        {
            var existingcategory= await _Context.Categories.FirstOrDefaultAsync(c => c.Id == request.Id);
            if (existingcategory is not null)
            {
                _Context.Entry(existingcategory).CurrentValues.SetValues(request);
                _Context.SaveChanges();
                return request;
            }
            return null;
        }
        public async Task<Category?> DeleteCategory(Guid id)
        {
            var existingcategory = await _Context.Categories.FirstOrDefaultAsync(c => c.Id == id);
            if (existingcategory is  null)
            {
                return null;
                
            }
            _Context.Categories.Remove(existingcategory);
            await _Context.SaveChangesAsync();
            return existingcategory;
        }
        public async Task<int?> GetCount(string? SearchText = null)
        {
            var categories = _Context.Categories.AsQueryable();
            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                var pattern = $"%{SearchText.Trim()}%";
                categories = categories.Where(x => EF.Functions.ILike(x.Name, pattern) || EF.Functions.ILike(x.URLHandle, pattern));
            }
            var categoryCount = await categories.CountAsync();
            return categoryCount;
        }
    }
}
