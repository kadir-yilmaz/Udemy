using Microsoft.AspNetCore.Mvc;
using Udemy.WebUI.Models.Catalogs;
using Udemy.WebUI.Services.Abstract;

namespace Udemy.WebUI.ViewComponents
{
    public class CategoryListViewComponent : ViewComponent
    {
        private readonly ICatalogService _catalogService;

        public CategoryListViewComponent(ICatalogService catalogService)
        {
            _catalogService = catalogService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var categories = await _catalogService.GetAllCategoryAsync();
            categories = categories?.OrderBy(x => x.Name != "Yazılım").ThenBy(x => x.Name).ToList();
            return View(categories ?? new List<CategoryViewModel>());
        }
    }
}
