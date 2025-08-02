using Microsoft.AspNetCore.Mvc;
using TequliesResturent.Data;
using TequliesResturent.Models;

namespace TequliesResturent.Controllers
{
    public class IngredientController : Controller
    {
        private Repository<Ingredient>? ingredients;

        public IngredientController(ApplicationDbContext context)
        {
            ingredients = new Repository<Ingredient>(context);
        }
        public async Task<IActionResult> Index()
        {
            return View(await ingredients.GetAllAsync());
        }
        public async Task<IActionResult> Details(int id)
        {

            var ingredient = await ingredients.GetByIdAsync(id, new QueryOptions<Ingredient>
            {
                Includes = "ProductIngredients.Product"
            });
            if (ingredient == null)
            {
                return NotFound();
            }
            return View(ingredient);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            return View();
        }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("IngredientId , Name")] Ingredient ingredient)
        {
            if (ModelState.IsValid)
            {
                await ingredients.AddAsync(ingredient);

                return RedirectToAction("Index");
            }
            return View(ingredient);
        }


        //Ingredients/Delete
        [HttpGet]
        public async Task<IActionResult> Delete(int id)
        {
            var ingredient = await ingredients.GetByIdAsync(id, new QueryOptions<Ingredient>
            {
                Includes = "ProductIngredients.Product"
            });
            if (ingredient == null)
            {
                return NotFound();
            }
            return View(ingredient);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Ingredient ingredient)
        {

            await ingredients.DeleteAsync(ingredient.IngredientId);
            return RedirectToAction("Index");


        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var ingredient = await ingredients.GetByIdAsync(id, new QueryOptions<Ingredient>
            {
                Includes = "ProductIngredients.Product"
            });
            if (ingredient == null)
            {
                return NotFound();
            }
            return View(ingredient);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Ingredient ingredient)
        {
            if (ModelState.IsValid)
            {
                await ingredients.UpdateAsync(ingredient);
                return RedirectToAction("Index");
            }
            return View(ingredient);
        }
    }
}
