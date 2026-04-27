using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Controllers
{
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: Products
        public async Task<IActionResult> Index(string? category, string? search)
        {
            var query = _context.Products.Include(p => p.ProductMaterials).AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(p => p.Category == category);
            }

            if (!string.IsNullOrEmpty(search))
            {
                query = query.Where(p => p.Name.Contains(search));
            }

            var products = await query.ToListAsync();
            
            // Получаем уникальные категории для фильтра
            ViewBag.Categories = await _context.Products.Select(p => p.Category).Distinct().ToListAsync();
            ViewBag.SelectedCategory = category;
            ViewBag.SearchString = search;
            
            return View(products);
        }

        // GET: Products/Details/5
        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.ProductMaterials)
                .ThenInclude(pm => pm.Material)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            return View(product);
        }

        // GET: Products/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Materials = await _context.Materials.ToListAsync();
            return View();
        }

        // POST: Products/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,Description,Specifications,Category,MinimalStock,ProductionTimePerUnit")] Product product, List<int> selectedMaterials, List<decimal> quantitiesNeeded)
        {
            if (ModelState.IsValid)
            {
                _context.Add(product);
                await _context.SaveChangesAsync();

                // Добавляем связи с материалами
                if (selectedMaterials != null)
                {
                    for (int i = 0; i < selectedMaterials.Count; i++)
                    {
                        var productMaterial = new ProductMaterial
                        {
                            ProductId = product.Id,
                            MaterialId = selectedMaterials[i],
                            QuantityNeeded = i < quantitiesNeeded.Count ? quantitiesNeeded[i] : 0
                        };
                        _context.ProductMaterials.Add(productMaterial);
                    }
                    await _context.SaveChangesAsync();
                }

                return RedirectToAction(nameof(Index));
            }

            ViewBag.Materials = await _context.Materials.ToListAsync();
            return View(product);
        }

        // GET: Products/Edit/5
        public async Task<IActionResult> Edit(int id)
        {
            var product = await _context.Products
                .Include(p => p.ProductMaterials)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            ViewBag.Materials = await _context.Materials.ToListAsync();
            ViewBag.ExistingMaterials = product.ProductMaterials.ToDictionary(pm => pm.MaterialId, pm => pm.QuantityNeeded);
            
            return View(product);
        }

        // POST: Products/Edit/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, [Bind("Id,Name,Description,Specifications,Category,MinimalStock,ProductionTimePerUnit")] Product product, List<int> selectedMaterials, List<decimal> quantitiesNeeded)
        {
            if (id != product.Id)
            {
                return NotFound();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    _context.Update(product);

                    // Удаляем старые связи
                    var oldMaterials = _context.ProductMaterials.Where(pm => pm.ProductId == id);
                    _context.ProductMaterials.RemoveRange(oldMaterials);

                    // Добавляем новые связи
                    if (selectedMaterials != null)
                    {
                        for (int i = 0; i < selectedMaterials.Count; i++)
                        {
                            var productMaterial = new ProductMaterial
                            {
                                ProductId = product.Id,
                                MaterialId = selectedMaterials[i],
                                QuantityNeeded = i < quantitiesNeeded.Count ? quantitiesNeeded[i] : 0
                            };
                            _context.ProductMaterials.Add(productMaterial);
                        }
                    }

                    await _context.SaveChangesAsync();
                }
                catch (DbUpdateConcurrencyException)
                {
                    if (!ProductExists(product.Id))
                    {
                        return NotFound();
                    }
                    throw;
                }
                return RedirectToAction(nameof(Index));
            }

            ViewBag.Materials = await _context.Materials.ToListAsync();
            return View(product);
        }

        // POST: Products/Delete/5
        [HttpPost, ActionName("Delete")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            var product = await _context.Products.FindAsync(id);
            if (product != null)
            {
                _context.Products.Remove(product);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        private bool ProductExists(int id)
        {
            return _context.Products.Any(e => e.Id == id);
        }
    }
}