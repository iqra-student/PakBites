using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TequliesResturent.Data;
using TequliesResturent.Models;
using TequliasRestaurant.Models;
using System.Threading.Tasks;
using System.Linq;

namespace TequliasRestaurant.Controllers
{
    [Authorize]
    public class OrderController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly Repository<Product> _products;
        private readonly Repository<Order> _orders;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrderController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
            _products = new Repository<Product>(context);
            _orders = new Repository<Order>(context);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = HttpContext.Session.Get<OrderViewModel>("OrderViewModel") ?? new OrderViewModel
            {
                OrderItems = new List<OrderItemViewModel>(),
                Products = await _products.GetAllAsync()
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> AddItem(int prodId, int prodQty)
        {
            var product = await _context.Products.FindAsync(prodId);
            if (product == null)
                return NotFound();

            var model = HttpContext.Session.Get<OrderViewModel>("OrderViewModel") ?? new OrderViewModel
            {
                OrderItems = new List<OrderItemViewModel>(),
                Products = await _products.GetAllAsync()
            };

            var existingItem = model.OrderItems.FirstOrDefault(oi => oi.ProductId == prodId);

            if (existingItem != null)
            {
                existingItem.Quantity += prodQty;
            }
            else
            {
                model.OrderItems.Add(new OrderItemViewModel
                {
                    ProductId = product.ProductId,
                    Price = product.Price,
                    Quantity = prodQty,
                    ProductName = product.Name
                });
            }

            model.TotalAmount = model.OrderItems.Sum(oi => oi.Price * oi.Quantity);

            HttpContext.Session.Set("OrderViewModel", model);

            return RedirectToAction("Create");
        }

        [HttpGet]
        public IActionResult Cart()
        {
            var model = HttpContext.Session.Get<OrderViewModel>("OrderViewModel");

            if (model == null || model.OrderItems.Count == 0)
                return RedirectToAction("Create");

            return View(model);
        }

        [HttpGet]
        public IActionResult Details()
        {
            return View(); // Form to collect user info (FullName, Address, etc.)
        }

        [HttpPost]
        public async Task<IActionResult> Details(UserInfoViewModel userInfo)
        {
            var model = HttpContext.Session.Get<OrderViewModel>("OrderViewModel");


            if (model == null || model.OrderItems.Count == 0)
                return RedirectToAction("Cart");

            var userId = _userManager.GetUserId(User);

            var order = new Order
            {
                OrderDate = DateTime.Now,
                TotalAmount = model.TotalAmount,
                UserId = userId,
                FullName = userInfo.FullName,
                Address = userInfo.Address,
                ContactNumber = userInfo.ContactNumber,
                PaymentMethod = userInfo.PaymentMethod,
                OrderItems = model.OrderItems.Select(item => new OrderItem
                {
                    ProductId = item.ProductId,
                    Quantity = item.Quantity,
                    UnitPrice = item.Price
                }).ToList()
            };

            await _orders.AddAsync(order);
            HttpContext.Session.Remove("OrderViewModel");

            TempData["SuccessMessage"] = "Your order has been placed successfully!";
            return RedirectToAction("OrderSuccess");
        }

        [HttpGet]
        public IActionResult OrderSuccess()
        {
            ViewBag.Message = TempData["SuccessMessage"]?.ToString();
            return View();
        }

        [HttpGet]
        public async Task<IActionResult> ViewOrders()
        {
            var userId = _userManager.GetUserId(User);

            var userOrders = await _orders.GetAllByIdAsync(userId, "UserId", new QueryOptions<Order>
            {
                Includes = "OrderItems.Product"
            });

            return View(userOrders);
        }
    }
}
