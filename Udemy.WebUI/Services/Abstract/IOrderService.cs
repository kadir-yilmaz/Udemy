using Udemy.WebUI.Models.Orders;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Udemy.WebUI.Services.Abstract
{
    public interface IOrderService
    {
        Task<OrderCreatedViewModel> CreateOrder(CheckoutInfoInput checkoutInfoInput);
        Task<OrderSuspendViewModel> SuspendOrder(CheckoutInfoInput checkoutInfoInput);
        Task<List<OrderViewModel>> GetOrder();
        Task<List<string>> GetOwnedCourseIds();
        Task<CourseOwnershipResult> CheckCourseOwnership(string courseId);
        Task<CourseSalesStats> GetCourseSalesStats(List<string> courseIds);
    }

    public class CourseOwnershipResult
    {
        public bool Owns { get; set; }
        public DateTime? PurchaseDate { get; set; }
    }

    public class CourseSalesStats
    {
        public int TotalSales { get; set; }
        public int UniqueBuyers { get; set; }
        public decimal TotalRevenue { get; set; }
    }
}

