using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using System.Diagnostics;
using Udemy.WebUI.Exceptions;
using Udemy.WebUI.Models;
using Udemy.WebUI.Services.Abstract;

namespace Udemy.WebUI.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ICatalogService _catalogService;
        private readonly IOrderService _orderService;
        private readonly IBasketService _basketService;

        public HomeController(
            ILogger<HomeController> logger, 
            ICatalogService catalogService,
            IOrderService orderService,
            IBasketService basketService)
        {
            _logger = logger;
            _catalogService = catalogService;
            _orderService = orderService;
            _basketService = basketService;
        }

        public async Task<IActionResult> Index(string? categoryId = null, string? search = null)
        {
            if (!string.IsNullOrEmpty(categoryId) || !string.IsNullOrEmpty(search))
            {
                return RedirectToAction(nameof(Courses), new { categoryId, search });
            }

            var courses = await _catalogService.GetAllCourseAsync() ?? new List<Models.Catalogs.CourseViewModel>();
            var categories = await _catalogService.GetAllCategoryAsync() ?? new List<Models.Catalogs.CategoryViewModel>();

            ViewBag.Categories = categories;
            ViewBag.HomeCategories = categories.Where(c => c.ShowOnHome).ToList();
            ViewBag.ShowcaseCourses = courses.Where(c => c.ShowOnHome).Take(5).ToList();
            ViewBag.OwnedCourseIds = await _orderService.GetOwnedCourseIds();

            return View(courses);
        }

        public async Task<IActionResult> Courses(string? categoryId = null, string? search = null, string? sort = null, int page = 1)
        {
            const int pageSize = 25; // 5x5 grid
            var allCourses = await _catalogService.GetAllCourseAsync() ?? new List<Models.Catalogs.CourseViewModel>();
            var categories = await _catalogService.GetAllCategoryAsync() ?? new List<Models.Catalogs.CategoryViewModel>();

            var childrenMap = categories
                .Where(c => !string.IsNullOrEmpty(c.ParentId))
                .GroupBy(c => c.ParentId!)
                .ToDictionary(g => g.Key, g => g.Select(x => x.Id).ToList());

            HashSet<string> GetSubtreeIds(string rootId)
            {
                var set = new HashSet<string> { rootId };
                if (childrenMap.TryGetValue(rootId, out var kids))
                {
                    foreach (var kid in kids)
                        foreach (var sub in GetSubtreeIds(kid))
                            set.Add(sub);
                }
                return set;
            }

            ViewBag.TotalCourseCount = allCourses.Count;
            ViewBag.CategoryCounts = categories.ToDictionary(
                c => c.Id,
                c => {
                    var ids = GetSubtreeIds(c.Id);
                    return allCourses.Count(course => ids.Contains(course.CategoryId));
                });

            var filtered = allCourses.AsEnumerable();

            if (!string.IsNullOrEmpty(categoryId))
            {
                var targetIds = GetSubtreeIds(categoryId);
                filtered = filtered.Where(x => targetIds.Contains(x.CategoryId));
                var selectedCat = categories.FirstOrDefault(x => x.Id == categoryId);
                ViewBag.SelectedCategoryName = selectedCat?.Name;
                ViewBag.SelectedCategoryId = categoryId;
            }

            if (!string.IsNullOrEmpty(search))
            {
                var trCompare = System.Globalization.CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
                var opts = System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace;
                filtered = filtered.Where(x =>
                    (x.Name != null && trCompare.IndexOf(x.Name, search, opts) >= 0) ||
                    (x.Description != null && trCompare.IndexOf(x.Description, search, opts) >= 0) ||
                    (x.UserName != null && trCompare.IndexOf(x.UserName, search, opts) >= 0) ||
                    (x.Category?.Name != null && trCompare.IndexOf(x.Category.Name, search, opts) >= 0));
                ViewBag.SearchQuery = search;
            }

            filtered = sort switch
            {
                "price_asc" => filtered.OrderBy(x => x.Price),
                "price_desc" => filtered.OrderByDescending(x => x.Price),
                _ => filtered
            };

            var totalFiltered = filtered.Count();
            var totalPages = Math.Max(1, (int)Math.Ceiling(totalFiltered / (double)pageSize));
            page = Math.Clamp(page, 1, totalPages);

            var pagedCourses = filtered
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToList();

            ViewBag.Sort = sort;
            ViewBag.CurrentPage = page;
            ViewBag.TotalPages = totalPages;
            ViewBag.TotalFilteredCount = totalFiltered;
            ViewBag.Categories = categories;
            ViewBag.OwnedCourseIds = await _orderService.GetOwnedCourseIds();

            return View("Courses", pagedCourses);
        }

        [HttpGet]
        public async Task<IActionResult> SearchSuggestions(string? q)
        {
            var term = (q ?? string.Empty).Trim();
            if (term.Length < 1)
            {
                return Json(new { suggestions = Array.Empty<object>(), courses = Array.Empty<object>() });
            }

            var trCompare = System.Globalization.CultureInfo.GetCultureInfo("tr-TR").CompareInfo;
            var opts = System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace;

            var coursesTask = _catalogService.GetAllCourseAsync();
            var categoriesTask = _catalogService.GetAllCategoryAsync();
            await Task.WhenAll(coursesTask, categoriesTask);

            var allCourses = coursesTask.Result ?? new List<Models.Catalogs.CourseViewModel>();
            var allCategories = categoriesTask.Result ?? new List<Models.Catalogs.CategoryViewModel>();

            var matchedCourses = allCourses
                .Where(c =>
                    (c.Name != null && trCompare.IndexOf(c.Name, term, opts) >= 0) ||
                    (c.Description != null && trCompare.IndexOf(c.Description, term, opts) >= 0) ||
                    (c.UserName != null && trCompare.IndexOf(c.UserName, term, opts) >= 0) ||
                    (c.Category?.Name != null && trCompare.IndexOf(c.Category.Name, term, opts) >= 0))
                .Take(5)
                .Select(c => new
                {
                    id = c.Id,
                    name = c.Name,
                    instructor = c.UserName ?? "Eğitmen",
                    pictureUrl = c.StockPictureUrl,
                    url = Udemy.WebUI.Extensions.SlugHelper.BuildCourseUrl(c.Name, c.Id)
                })
                .ToList();

            var suggestionTexts = new List<string> { term };

            foreach (var cat in allCategories.Where(c => !string.IsNullOrWhiteSpace(c.Name) && trCompare.IndexOf(c.Name, term, opts) >= 0))
            {
                if (!suggestionTexts.Any(s => string.Equals(s, cat.Name, StringComparison.OrdinalIgnoreCase)))
                    suggestionTexts.Add(cat.Name);
                if (suggestionTexts.Count >= 6) break;
            }

            foreach (var c in matchedCourses)
            {
                if (!string.IsNullOrWhiteSpace(c.name) &&
                    !suggestionTexts.Any(s => string.Equals(s, c.name, StringComparison.OrdinalIgnoreCase)))
                {
                    suggestionTexts.Add(c.name);
                }
                if (suggestionTexts.Count >= 6) break;
            }

            var suggestions = suggestionTexts
                .Take(6)
                .Select(text => new
                {
                    text,
                    url = "/Home/Courses?search=" + Uri.EscapeDataString(text)
                })
                .ToList();

            return Json(new { suggestions, courses = matchedCourses });
        }

        public async Task<IActionResult> CoursesBySlug(string slug, string? search = null, string? sort = null, int page = 1)
        {
            var (_, categoryId) = Udemy.WebUI.Extensions.SlugHelper.ParseCategorySlug(slug);
            if (string.IsNullOrEmpty(categoryId))
                return RedirectToAction(nameof(Courses));

            return await Courses(categoryId, search, sort, page);
        }

        public async Task<IActionResult> DetailBySlug(string slug)
        {
            var (_, id) = Udemy.WebUI.Extensions.SlugHelper.ParseProductSlug(slug);
            if (string.IsNullOrEmpty(id))
                return RedirectToAction(nameof(Index));

            return await Detail(id);
        }

        public async Task<IActionResult> Detail(string id)
        {
            var course = await _catalogService.GetByCourseId(id);
            
            if (course == null)
            {
                return RedirectToAction(nameof(Index));
            }
            
            // Kullanıcı bu kursa sahip mi kontrol et
            var ownership = await _orderService.CheckCourseOwnership(id);
            ViewBag.IsOwned = ownership.Owns;
            ViewBag.PurchaseDate = ownership.PurchaseDate;

            var inBasket = false;
            if (!ownership.Owns)
            {
                try
                {
                    var basket = await _basketService.Get();
                    inBasket = basket?.BasketItems?.Any(x => x.CourseId == id) == true;
                }
                catch
                {
                    inBasket = false;
                }
            }
            ViewBag.InBasket = inBasket;

            return View("Detail", course);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            var errorFeature = HttpContext.Features.Get<IExceptionHandlerFeature>();

            if (errorFeature != null && errorFeature.Error is UnAuthorizeException)
            {
                return RedirectToAction(nameof(AuthController.Logout), "Auth");
            }

            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}

