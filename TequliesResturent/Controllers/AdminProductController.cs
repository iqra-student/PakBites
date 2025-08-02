using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using TequliesResturent.Data;
using TequliesResturent.Models;

namespace TequliesResturent.Controllers
{
    public class AdminProductController : Controller
    {
        private Repository<Product> products;
        private Repository<Ingredient> ingredients;
        private Repository<Category> categories;
        private readonly IWebHostEnvironment _webHostEnvironment;

        public AdminProductController(ApplicationDbContext context, IWebHostEnvironment webHostEnvironment)
        {
            products = new Repository<Product>(context);
            ingredients = new Repository<Ingredient>(context);
            categories = new Repository<Category>(context);
            _webHostEnvironment = webHostEnvironment;
        }

        public async Task<IActionResult> Index()
        {
            return View(await products.GetAllAsync());
        }

        [HttpGet]
        public async Task<IActionResult> AddEdit(int id)
        {
            ViewBag.Ingredients = await ingredients.GetAllAsync();
            ViewBag.Categories = await categories.GetAllAsync();
            if (id == 0)
            {
                ViewBag.Operation = "Add";
                return View(new Product());
            }
            else
            {
                Product product = await products.GetByIdAsync(id, new QueryOptions<Product>
                {
                    Includes = "ProductIngredients.Ingredient, Category"
                });
                ViewBag.Operation = "Edit";
                return View(product);
            }
        }

        [HttpPost]
        public async Task<IActionResult> AddEdit(Product product, int[] ingredientIds, int catId)
        {
            ViewBag.Ingredients = await ingredients.GetAllAsync();
            ViewBag.Categories = await categories.GetAllAsync();

            // Validate that the category exists
            if (catId <= 0)
            {
                ModelState.AddModelError("", "Please select a category.");
                ViewBag.Operation = product.ProductId == 0 ? "Add" : "Edit";
                return View(product);
            }

            var categoryExists = await categories.GetByIdAsync(catId, new QueryOptions<Category>());
            if (categoryExists == null)
            {
                ModelState.AddModelError("", "Selected category does not exist.");
                ViewBag.Operation = product.ProductId == 0 ? "Add" : "Edit";
                return View(product);
            }

            if (ModelState.IsValid)
            {
                // Handle file upload
                if (product.ImageFile != null)
                {
                    string uploadsFolder = Path.Combine(_webHostEnvironment.WebRootPath, "images");

                    // Create directory if it doesn't exist
                    if (!Directory.Exists(uploadsFolder))
                    {
                        Directory.CreateDirectory(uploadsFolder);
                    }

                    string uniqueFileName = Guid.NewGuid().ToString() + "_" + product.ImageFile.FileName;
                    string filePath = Path.Combine(uploadsFolder, uniqueFileName);

                    using (var fileStream = new FileStream(filePath, FileMode.Create))
                    {
                        await product.ImageFile.CopyToAsync(fileStream);
                    }

                    // Store the relative path with /images/ prefix for consistency
                    product.ImageUrl = "/images/" + uniqueFileName;
                }
                else if (product.ProductId > 0)
                {
                    // For editing, keep the existing image URL if no new image is uploaded
                    var existingProduct = await products.GetByIdAsync(product.ProductId, new QueryOptions<Product>());
                    if (existingProduct != null)
                    {
                        product.ImageUrl = existingProduct.ImageUrl;
                    }
                }

                if (product.ProductId == 0)
                {
                    // Adding new product
                    product.CategoryId = catId;

                    // Initialize ProductIngredients collection if null
                    if (product.ProductIngredients == null)
                    {
                        product.ProductIngredients = new List<ProductIngredient>();
                    }

                    // Add ingredients to the product
                    if (ingredientIds != null && ingredientIds.Length > 0)
                    {
                        foreach (int id in ingredientIds)
                        {
                            // Verify ingredient exists
                            var ingredientExists = await ingredients.GetByIdAsync(id, new QueryOptions<Ingredient>());
                            if (ingredientExists != null)
                            {
                                product.ProductIngredients.Add(new ProductIngredient
                                {
                                    IngredientId = id,
                                    ProductId = 0 // Will be set automatically when product is saved
                                });
                            }
                        }
                    }

                    try
                    {
                        await products.AddAsync(product);
                        return RedirectToAction("Index", "AdminProduct");
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", $"Error adding product: {ex.GetBaseException().Message}");
                        ViewBag.Operation = "Add";
                        return View(product);
                    }
                }
                else
                {
                    // Editing existing product
                    var existingProduct = await products.GetByIdAsync(product.ProductId, new QueryOptions<Product> { Includes = "ProductIngredients" });

                    if (existingProduct == null)
                    {
                        ModelState.AddModelError("", "Product not found.");
                        return View(product);
                    }

                    // Update product properties
                    existingProduct.Name = product.Name;
                    existingProduct.Description = product.Description;
                    existingProduct.Price = product.Price;
                    existingProduct.Stock = product.Stock;
                    existingProduct.CategoryId = catId;

                    // Only update image if a new one was uploaded
                    if (!string.IsNullOrEmpty(product.ImageUrl))
                    {
                        existingProduct.ImageUrl = product.ImageUrl;
                    }

                    // Update product ingredients
                    existingProduct.ProductIngredients?.Clear();
                    if (ingredientIds != null && ingredientIds.Length > 0)
                    {
                        foreach (int id in ingredientIds)
                        {
                            existingProduct.ProductIngredients?.Add(new ProductIngredient { IngredientId = id, ProductId = product.ProductId });
                        }
                    }

                    try
                    {
                        await products.UpdateAsync(existingProduct);
                    }
                    catch (Exception ex)
                    {
                        ModelState.AddModelError("", $"Error: {ex.GetBaseException().Message}");
                        return View(product);
                    }

                    return RedirectToAction("Index", "AdminProduct");
                }
            }

            // If we got this far, something failed, redisplay form
            ViewBag.Operation = product.ProductId == 0 ? "Add" : "Edit";
            return View(product);
        }

        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                // Get the product to delete the image file as well
                var product = await products.GetByIdAsync(id, new QueryOptions<Product>());
                if (product != null && !string.IsNullOrEmpty(product.ImageUrl))
                {
                    string imagePath = Path.Combine(_webHostEnvironment.WebRootPath, product.ImageUrl.TrimStart('/'));
                    if (System.IO.File.Exists(imagePath))
                    {
                        System.IO.File.Delete(imagePath);
                    }
                }

                await products.DeleteAsync(id);
                return RedirectToAction("Index", "AdminProduct");
            }
            catch
            {
                TempData["Error"] = "Product could not be deleted.";
                return RedirectToAction("Index", "AdminProduct");
            }
        }

        // Diagnostic action to check categories
        [HttpGet]
        public async Task<IActionResult> CheckCategories()
        {
            var allCategories = await categories.GetAllAsync();
            var categoryInfo = allCategories.Select(c => new { c.CategoryId, c.Name }).ToList();

            return Json(new
            {
                message = "Categories in database:",
                categories = categoryInfo,
                count = categoryInfo.Count
            });
        }

        // Action to fix existing image URLs
        [HttpGet]
        public async Task<IActionResult> FixImageUrls()
        {
            try
            {
                var allProducts = await products.GetAllAsync();
                int fixedCount = 0;

                foreach (var product in allProducts)
                {
                    if (!string.IsNullOrEmpty(product.ImageUrl) &&
                        !product.ImageUrl.StartsWith("/images/") &&
                        !product.ImageUrl.StartsWith("/"))
                    {
                        // Store the old URL for logging
                        string oldUrl = product.ImageUrl;

                        // Fix the URL by adding /images/ prefix
                        product.ImageUrl = "/images/" + product.ImageUrl;

                        // Update the product
                        await products.UpdateAsync(product);
                        fixedCount++;

                        // Log the change
                        System.Diagnostics.Debug.WriteLine($"Fixed: {oldUrl} → {product.ImageUrl}");
                    }
                }

                TempData["Success"] = $"Successfully fixed {fixedCount} image URLs!";
                return RedirectToAction("Index");
            }
            catch (Exception ex)
            {
                TempData["Error"] = $"Error fixing image URLs: {ex.Message}";
                return RedirectToAction("Index");
            }
        }
    }
}