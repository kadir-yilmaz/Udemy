using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Udemy.WebUI.Services.Abstract;

namespace Udemy.WebUI.Areas.Instructor.Controllers
{
    [Area("Instructor")]
    [Authorize]
    public class HomeController : Controller
    {
        private readonly ICatalogService _catalogService;
        private readonly IDiscountService _discountService;
        private readonly IOrderService _orderService;
        private readonly IUserService _userService;

        public HomeController(
            ICatalogService catalogService,
            IDiscountService discountService,
            IOrderService orderService,
            IUserService userService)
        {
            _catalogService = catalogService;
            _discountService = discountService;
            _orderService = orderService;
            _userService = userService;
        }

        public async Task<IActionResult> Index()
        {
            var userId = _userService.GetUserId;
            var coursesTask = _catalogService.GetAllCourseByUserIdAsync(userId);
            var discountsTask = _discountService.GetDiscountsByUserId(userId);

            await Task.WhenAll(coursesTask, discountsTask);

            var courses = await coursesTask ?? new();
            var discounts = await discountsTask ?? new();
            var courseIds = courses.Select(c => c.Id).Where(id => !string.IsNullOrEmpty(id)).ToList();
            var salesStats = await _orderService.GetCourseSalesStats(courseIds);

            ViewBag.TotalCourses = courses.Count;
            ViewBag.TotalCoupons = discounts.Count;
            ViewBag.TotalBuyers = salesStats.UniqueBuyers;
            ViewBag.TotalSales = salesStats.TotalSales;
            ViewBag.TotalRevenue = salesStats.TotalRevenue;
            ViewBag.TotalDuration = courses.Sum(c => c.Feature?.Duration ?? 0);

            return View();
        }
    }
}
