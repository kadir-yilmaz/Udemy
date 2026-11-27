using Udemy.Catalog.API.Dtos;

namespace Udemy.Catalog.API.Services.Abstract
{
    public interface ICategoryService
    {
        Task<List<CategoryDto>> GetAllAsync();
        Task<CategoryDto> CreateAsync(CategoryCreateDto category);
        Task<CategoryDto> GetByIdAsync(string id);
        Task<bool> UpdateShowOnHomeAsync(string id, bool showOnHome);
        Task<bool> UpdateAsync(CategoryUpdateDto categoryUpdateDto);
        Task<bool> DeleteAsync(string id, bool deleteCourses);
    }

}
