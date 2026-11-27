using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Udemy.WebUI.Services.Abstract;

namespace Udemy.WebUI.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly ICatalogService _catalogService;
    private readonly INotyfService _notyf;

    public CategoriesController(ICatalogService catalogService, INotyfService notyf)
    {
        _catalogService = catalogService;
        _notyf = notyf;
    }

    public async Task<IActionResult> Index()
    {
        var categories = await _catalogService.GetAllCategoryAsync() ?? new();
        var courses = await _catalogService.GetAllCourseAsync() ?? new();

        ViewBag.CourseCounts = courses
            .GroupBy(c => c.CategoryId)
            .ToDictionary(g => g.Key, g => g.Count());

        return View(categories);
    }

    [HttpPost]
    public async Task<IActionResult> Create(string name, string? parentId = null, bool showOnHome = true)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            _notyf.Warning("Kategori adı boş olamaz.");
            return RedirectToAction(nameof(Index));
        }

        var ok = await _catalogService.CreateCategoryAsync(name.Trim(), parentId, showOnHome);
        if (ok)
            _notyf.Success($"'{name.Trim()}' kategorisi eklendi.");
        else
            _notyf.Error("Kategori eklenemedi.");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Edit(string id, string name, string? parentId = null, bool showOnHome = false)
    {
        if (string.IsNullOrWhiteSpace(id) || string.IsNullOrWhiteSpace(name))
        {
            _notyf.Warning("Kategori adı boş olamaz.");
            return RedirectToAction(nameof(Index));
        }

        var ok = await _catalogService.UpdateCategoryAsync(id, name.Trim(), parentId, showOnHome);
        if (ok)
            _notyf.Success($"'{name.Trim()}' güncellendi.");
        else
            _notyf.Error("Kategori güncellenemedi.");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id, bool deleteCourses = false)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            _notyf.Warning("Geçersiz kategori.");
            return RedirectToAction(nameof(Index));
        }

        var ok = await _catalogService.DeleteCategoryAsync(id, deleteCourses);
        if (ok)
            _notyf.Success(deleteCourses ? "Kategori ve içindeki kurslar silindi." : "Kategori silindi (kurslar korundu).");
        else
            _notyf.Error("Kategori silinemedi.");

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> ToggleShowOnHome([FromBody] ToggleShowOnHomeRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Id))
            return BadRequest(new { success = false });

        var ok = await _catalogService.UpdateCategoryShowOnHomeAsync(req.Id, req.ShowOnHome);
        return ok ? Ok(new { success = true }) : StatusCode(500, new { success = false });
    }

    public record ToggleShowOnHomeRequest(string Id, bool ShowOnHome);
}
