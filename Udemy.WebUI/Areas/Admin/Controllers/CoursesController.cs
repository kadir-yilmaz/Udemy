using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Udemy.WebUI.Services.Abstract;

namespace Udemy.WebUI.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CoursesController : Controller
{
    private readonly ICatalogService _catalogService;
    private readonly INotyfService _notyf;

    public CoursesController(ICatalogService catalogService, INotyfService notyf)
    {
        _catalogService = catalogService;
        _notyf = notyf;
    }

    public async Task<IActionResult> Index(string? instructorId = null, string? categoryId = null)
    {
        var allCourses = await _catalogService.GetAllCourseAsync() ?? new();
        var categories = await _catalogService.GetAllCategoryAsync() ?? new();

        var instructors = allCourses
            .GroupBy(c => new { UserId = c.UserId ?? "unknown", UserName = string.IsNullOrWhiteSpace(c.UserName) ? "Bilinmeyen Eğitmen" : c.UserName })
            .Select(g => new InstructorFilterItem(g.Key.UserId, g.Key.UserName, g.Count()))
            .OrderByDescending(x => x.Count)
            .ToList();

        var filtered = allCourses.AsEnumerable();
        if (!string.IsNullOrEmpty(instructorId))
            filtered = filtered.Where(c => c.UserId == instructorId);
        if (!string.IsNullOrEmpty(categoryId))
            filtered = filtered.Where(c => c.CategoryId == categoryId);

        ViewBag.Instructors = instructors;
        ViewBag.Categories = categories;
        ViewBag.SelectedInstructorId = instructorId;
        ViewBag.SelectedCategoryId = categoryId;

        return View(filtered.ToList());
    }

    [HttpPost]
    public async Task<IActionResult> ToggleShowOnHome(string id, bool showOnHome, string? instructorId = null, string? categoryId = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            _notyf.Warning("Geçersiz kurs ID.");
            return RedirectToAction(nameof(Index), new { instructorId, categoryId });
        }

        var ok = await _catalogService.UpdateCourseShowOnHomeAsync(id, showOnHome);
        if (ok)
            _notyf.Success(showOnHome ? "Kurs ana sayfa vitrinine (Çok Satanlar) eklendi." : "Kurs ana sayfa vitrininden kaldırıldı.");
        else
            _notyf.Error("Vitrin durumu güncellenemedi.");

        return RedirectToAction(nameof(Index), new { instructorId, categoryId });
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id, string? instructorId = null, string? categoryId = null)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            _notyf.Warning("Geçersiz kurs ID.");
            return RedirectToAction(nameof(Index), new { instructorId, categoryId });
        }

        var ok = await _catalogService.DeleteCourseAsync(id);
        if (ok)
            _notyf.Success("Kurs başarıyla kaldırıldı.");
        else
            _notyf.Error("Kurs kaldırılırken hata oluştu.");

        return RedirectToAction(nameof(Index), new { instructorId, categoryId });
    }

    public record InstructorFilterItem(string UserId, string UserName, int Count);
}
