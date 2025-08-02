using Microsoft.AspNetCore.Mvc;
using System.Threading.Tasks;
using TequliesResturent.Data;
using TequliesResturent.Models;

namespace TequliesResturent.Controllers
{
    public class ProductController : Controller
    {
        private Repository<Product> products;

        public ProductController(ApplicationDbContext context)
        {
            this.products = new Repository<Product>(context);
        }
        public async Task<IActionResult> Index()
        {
            return View(await products.GetAllAsync());
        }

        public async Task<IActionResult> Details(int id)
        {
            var options = new QueryOptions<Product>
            {
                Includes = "ProductIngredients.Ingredient" // optional
            };
            var product = await products.GetByIdAsync(id, options);

            if (product == null)
            {
                return NotFound();
            }
            return View(product);
        }
    }
}
