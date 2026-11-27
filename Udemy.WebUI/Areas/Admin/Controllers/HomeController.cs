using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Udemy.WebUI.Services.Abstract;

namespace Udemy.WebUI.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class HomeController : Controller
{
    private readonly ICatalogService _catalogService;

    public HomeController(ICatalogService catalogService)
    {
        _catalogService = catalogService;
    }

    public async Task<IActionResult> Index()
    {
        var courses = await _catalogService.GetAllCourseAsync() ?? new();
        var categories = await _catalogService.GetAllCategoryAsync() ?? new();

        ViewBag.TotalCourses = courses.Count;
        ViewBag.TotalCategories = categories.Count;
        ViewBag.HomeCategoriesCount = categories.Count(c => c.ShowOnHome);
        ViewBag.RecentCourses = courses.Take(8).ToList();

        return View();
    }
}
