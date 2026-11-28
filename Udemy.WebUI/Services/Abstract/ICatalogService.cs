using Udemy.WebUI.Models.Catalogs;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Udemy.WebUI.Services.Abstract
{
    public interface ICatalogService
    {
        Task<List<CourseViewModel>> GetAllCourseAsync();

        Task<List<CategoryViewModel>> GetAllCategoryAsync();

        Task<List<CourseViewModel>> GetAllCourseByUserIdAsync(string userId);

        Task<CourseViewModel> GetByCourseId(string courseId);

        Task<bool> CreateCourseAsync(CourseCreateInput courseCreateInput);

        Task<bool> UpdateCourseAsync(CourseUpdateInput courseUpdateInput);

        Task<bool> DeleteCourseAsync(string courseId);

        Task<bool> UpdateCourseShowOnHomeAsync(string courseId, bool showOnHome);

        Task<bool> UpdateCategoryShowOnHomeAsync(string categoryId, bool showOnHome);

        Task<bool> CreateCategoryAsync(string name, string? parentId = null, bool showOnHome = true);

        Task<bool> UpdateCategoryAsync(string id, string name, string? parentId = null, bool showOnHome = true);

        Task<bool> DeleteCategoryAsync(string id, bool deleteCourses = false);
    }
}
