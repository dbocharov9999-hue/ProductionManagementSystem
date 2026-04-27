using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ProductsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/products
        // GET: api/products?category=Электроника
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Product>>> GetProducts([FromQuery] string? category = null)
        {
            var query = _context.Products.AsQueryable();

            if (!string.IsNullOrEmpty(category))
            {
                query = query.Where(p => p.Category == category);
            }

            return await query.ToListAsync();
        }

        // GET: api/products/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Product>> GetProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);

            if (product == null)
            {
                return NotFound();
            }

            return product;
        }

        // GET: api/products/{id}/materials
        [HttpGet("{id}/materials")]
        public async Task<ActionResult<IEnumerable<ProductMaterial>>> GetProductMaterials(int id)
        {
            var product = await _context.Products.FindAsync(id);
            
            if (product == null)
            {
                return NotFound();
            }

            var materials = await _context.ProductMaterials
                .Include(pm => pm.Material)
                .Where(pm => pm.ProductId == id)
                .ToListAsync();

            return materials;
        }

        // POST: api/products
        [HttpPost]
        public async Task<ActionResult<Product>> PostProduct([FromBody] CreateProductRequest request)
        {
            var product = new Product
            {
                Name = request.Name,
                Description = request.Description ?? "",
                Specifications = request.Specifications ?? "",
                Category = request.Category ?? "",
                MinimalStock = request.MinimalStock,
                ProductionTimePerUnit = request.ProductionTimePerUnit
            };

            _context.Products.Add(product);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
        }

        // POST: api/products/{id}/materials
        [HttpPost("{id}/materials")]
        public async Task<IActionResult> AddMaterialToProduct(int id, [FromBody] AddMaterialRequest request)
        {
            var product = await _context.Products.FindAsync(id);
            if (product == null)
            {
                return NotFound("Продукт не найден");
            }

            var material = await _context.Materials.FindAsync(request.MaterialId);
            if (material == null)
            {
                return NotFound("Материал не найден");
            }

            var existingLink = await _context.ProductMaterials
                .FirstOrDefaultAsync(pm => pm.ProductId == id && pm.MaterialId == request.MaterialId);

            if (existingLink != null)
            {
                return BadRequest("Связь уже существует");
            }

            var productMaterial = new ProductMaterial
            {
                ProductId = id,
                MaterialId = request.MaterialId,
                QuantityNeeded = request.QuantityNeeded
            };

            _context.ProductMaterials.Add(productMaterial);
            await _context.SaveChangesAsync();

            return Ok(productMaterial);
        }

        // PUT: api/products/{id}
        [HttpPut("{id}")]
        public async Task<IActionResult> PutProduct(int id, [FromBody] UpdateProductRequest request)
        {
            var product = await _context.Products.FindAsync(id);
            
            if (product == null)
            {
                return NotFound();
            }

            product.Name = request.Name;
            product.Description = request.Description ?? "";
            product.Specifications = request.Specifications ?? "";
            product.Category = request.Category ?? "";
            product.MinimalStock = request.MinimalStock;
            product.ProductionTimePerUnit = request.ProductionTimePerUnit;

            await _context.SaveChangesAsync();

            return Ok(product);
        }

        // DELETE: api/products/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProduct(int id)
        {
            var product = await _context.Products.FindAsync(id);
            
            if (product == null)
            {
                return NotFound();
            }

            _context.Products.Remove(product);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }

    // DTO классы для запросов
    public class CreateProductRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Specifications { get; set; }
        public string? Category { get; set; }
        public int MinimalStock { get; set; }
        public int ProductionTimePerUnit { get; set; }
    }

    public class UpdateProductRequest
    {
        public string Name { get; set; } = string.Empty;
        public string? Description { get; set; }
        public string? Specifications { get; set; }
        public string? Category { get; set; }
        public int MinimalStock { get; set; }
        public int ProductionTimePerUnit { get; set; }
    }

    public class AddMaterialRequest
    {
        public int MaterialId { get; set; }
        public decimal QuantityNeeded { get; set; }
    }
}