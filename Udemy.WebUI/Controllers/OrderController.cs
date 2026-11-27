using AspNetCoreHero.ToastNotification.Abstractions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Udemy.WebUI.Models.Orders;
using Udemy.WebUI.Services.Abstract;

namespace Udemy.WebUI.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly IBasketService _basketService;
        private readonly IOrderService _orderService;
        private readonly INotyfService _notyf;

        public OrderController(IBasketService basketService, IOrderService orderService, INotyfService notyf)
        {
            _basketService = basketService;
            _orderService = orderService;
            _notyf = notyf;
        }

        public async Task<IActionResult> Checkout()
        {
            await PopulateCheckoutViewAsync();
            return View(new CheckoutInfoInput());
        }

        [HttpPost]
        public async Task<IActionResult> Checkout(CheckoutInfoInput checkoutInfoInput)
        {
            if (!ModelState.IsValid)
            {
                await PopulateCheckoutViewAsync();
                _notyf.Warning("Lütfen adres ve kart bilgilerinizi kontrol edin.");
                return View(checkoutInfoInput);
            }

            var orderSuspend = await _orderService.SuspendOrder(checkoutInfoInput);

            if (!orderSuspend.IsSuccessful)
            {
                await PopulateCheckoutViewAsync();
                _notyf.Error("Ödeme işlemi şu anda tamamlanamadı. Lütfen bilgilerinizi kontrol edip tekrar deneyin.");
                return View(checkoutInfoInput);
            }

            var orderId = new Random().Next(1, 1000);
            TempData["OrderSuccess"] = true;
            TempData["OrderId"] = orderId;
            return RedirectToAction("Index", "Home");
        }

        public IActionResult SuccessfulCheckout(int orderId)
        {
            ViewBag.orderId = orderId;
            return View();
        }

        public async Task<IActionResult> CheckoutHistory()
        {
            return View(await _orderService.GetOrder());
        }

        private async Task PopulateCheckoutViewAsync()
        {
            var basket = await _basketService.Get();
            ViewBag.basket = basket;

            ViewBag.ExpireMonths = Enumerable.Range(1, 12)
                .Select(x => x.ToString("00"))
                .ToList();

            var currentYear = DateTime.UtcNow.Year % 100;
            ViewBag.ExpireYears = Enumerable.Range(currentYear, 10)
                .Select(x => x.ToString("00"))
                .ToList();
        }
    }
}
