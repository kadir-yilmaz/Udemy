using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Udemy.WebUI.Models.Catalogs;
using Udemy.WebUI.Services.Abstract;

namespace Udemy.WebUI.Areas.Instructor.Controllers
{
    [Area("Instructor")]
    [Authorize]
    public class CoursesController : Controller
    {
        private readonly ICatalogService _catalogService;
        private readonly IUserService _userService;

        public CoursesController(ICatalogService catalogService, IUserService userService)
        {
            _catalogService = catalogService;
            _userService = userService;
        }

        public async Task<IActionResult> Index()
        {
            return View(await _catalogService.GetAllCourseByUserIdAsync(_userService.GetUserId));
        }

        public async Task<IActionResult> Create()
        {
            var categories = await _catalogService.GetAllCategoryAsync();
            var selectedId = categories?.FirstOrDefault(x => x.Name == "Yazılım")?.Id;
            ViewBag.categoryList = BuildCategorySelectList(categories, selectedId);
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> Create(CourseCreateInput courseCreateInput)
        {
            var categories = await _catalogService.GetAllCategoryAsync();
            ViewBag.categoryList = BuildCategorySelectList(categories, courseCreateInput.CategoryId);

            if (!ModelState.IsValid)
            {
                return View(courseCreateInput);
            }

            courseCreateInput.UserId = _userService.GetUserId;
            var result = await _catalogService.CreateCourseAsync(courseCreateInput);

            if (!result)
            {
                ModelState.AddModelError(string.Empty, "Kurs oluşturulurken bir hata oluştu.");
                return View(courseCreateInput);
            }

            return RedirectToAction(nameof(Index));
        }

        public async Task<IActionResult> Update(string id)
        {
            var course = await _catalogService.GetByCourseId(id);
            var categories = await _catalogService.GetAllCategoryAsync();

            if (course == null)
            {
                return RedirectToAction(nameof(Index));
            }

            ViewBag.categoryList = BuildCategorySelectList(categories, course.CategoryId);

            CourseUpdateInput courseUpdateInput = new()
            {
                Id = course.Id,
                Name = course.Name,
                Description = course.Description,
                Price = course.Price,
                Feature = course.Feature,
                CategoryId = course.CategoryId,
                UserId = course.UserId,
                Picture = course.Picture
            };

            return View(courseUpdateInput);
        }

        [HttpPost]
        public async Task<IActionResult> Update(CourseUpdateInput courseUpdateInput)
        {
            var categories = await _catalogService.GetAllCategoryAsync();
            ViewBag.categoryList = BuildCategorySelectList(categories, courseUpdateInput.CategoryId);

            if (!ModelState.IsValid)
            {
                return View(courseUpdateInput);
            }

            var result = await _catalogService.UpdateCourseAsync(courseUpdateInput);

            if (!result)
            {
                ModelState.AddModelError(string.Empty, "Kurs güncellenirken bir hata oluştu.");
                return View(courseUpdateInput);
            }

            return RedirectToAction(nameof(Index));
        }

        private static SelectList BuildCategorySelectList(List<CategoryViewModel>? categories, string? selectedId = null)
        {
            var all = categories ?? new List<CategoryViewModel>();
            var roots = all.Where(c => string.IsNullOrEmpty(c.ParentId))
                .OrderBy(c => c.Name != "Yazılım")
                .ThenBy(c => c.Name)
                .ToList();
            var childrenMap = all.Where(c => !string.IsNullOrEmpty(c.ParentId))
                .GroupBy(c => c.ParentId!)
                .ToDictionary(g => g.Key, g => g.OrderBy(x => x.Name).ToList());

            var items = new List<CategoryOption>();
            void Traverse(List<CategoryViewModel> nodes, string prefix)
            {
                foreach (var n in nodes)
                {
                    var label = string.IsNullOrEmpty(prefix) ? n.Name : $"{prefix} > {n.Name}";
                    items.Add(new CategoryOption(n.Id, label));
                    if (childrenMap.TryGetValue(n.Id, out var kids))
                        Traverse(kids, label);
                }
            }
            Traverse(roots, "");

            return new SelectList(items, "Id", "Label", selectedId);
        }

        private record CategoryOption(string Id, string Label);

        public async Task<IActionResult> Delete(string id)
        {
            await _catalogService.DeleteCourseAsync(id);
            return RedirectToAction(nameof(Index));
        }
    }
}
