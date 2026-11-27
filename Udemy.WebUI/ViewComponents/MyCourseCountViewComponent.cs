using Microsoft.AspNetCore.Mvc;
using Udemy.WebUI.Services.Abstract;

namespace Udemy.WebUI.ViewComponents
{
    public class MyCourseCountViewComponent : ViewComponent
    {
        private readonly IOrderService _orderService;

        public MyCourseCountViewComponent(IOrderService orderService)
        {
            _orderService = orderService;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            try
            {
                var ownedIds = await _orderService.GetOwnedCourseIds();
                return View(ownedIds?.Count ?? 0);
            }
            catch
            {
                return View(0);
            }
        }
    }
}
