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

        var instructorStats = courses
            .GroupBy(c => new { UserId = c.UserId ?? "unknown", UserName = string.IsNullOrWhiteSpace(c.UserName) ? "Bilinmeyen Eğitmen" : c.UserName })
            .Select(g => new InstructorSummaryItem
            {
                UserId = g.Key.UserId,
                UserName = g.Key.UserName,
                CourseCount = g.Count(),
                TotalDuration = g.Sum(x => x.Feature?.Duration ?? 0),
                AveragePrice = g.Average(x => x.Price)
            })
            .OrderByDescending(x => x.CourseCount)
            .ToList();

        ViewBag.TotalInstructors = instructorStats.Count;
        ViewBag.TotalCourses = courses.Count;
        ViewBag.TotalCategories = categories.Count;
        ViewBag.HomeCategoriesCount = categories.Count(c => c.ShowOnHome);
        ViewBag.InstructorStats = instructorStats;
        ViewBag.RecentCourses = courses.Take(6).ToList();

        return View();
    }

    public class InstructorSummaryItem
    {
        public string UserId { get; set; } = string.Empty;
        public string UserName { get; set; } = string.Empty;
        public int CourseCount { get; set; }
        public int TotalDuration { get; set; }
        public decimal AveragePrice { get; set; }
    }
}
