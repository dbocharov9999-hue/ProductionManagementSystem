using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class MaterialsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public MaterialsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/materials
        // GET: api/materials?low_stock=true
        [HttpGet]
        public async Task<ActionResult<IEnumerable<Material>>> GetMaterials([FromQuery] bool low_stock = false)
        {
            var query = _context.Materials.AsQueryable();

            if (low_stock)
            {
                query = query.Where(m => m.Quantity <= m.MinimalStock);
            }

            return await query.ToListAsync();
        }

        // GET: api/materials/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<Material>> GetMaterial(int id)
        {
            var material = await _context.Materials.FindAsync(id);

            if (material == null)
            {
                return NotFound();
            }

            return material;
        }

        // POST: api/materials
        [HttpPost]
        public async Task<ActionResult<Material>> PostMaterial([FromBody] CreateMaterialRequest request)
        {
            var material = new Material
            {
                Name = request.Name,
                Quantity = request.Quantity,
                UnitOfMeasure = request.UnitOfMeasure,
                MinimalStock = request.MinimalStock
            };

            _context.Materials.Add(material);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetMaterial), new { id = material.Id }, material);
        }

        // PUT: api/materials/{id}/stock
        [HttpPut("{id}/stock")]
        public async Task<IActionResult> UpdateStock(int id, [FromBody] UpdateStockRequest request)
        {
            var material = await _context.Materials.FindAsync(id);
            
            if (material == null)
            {
                return NotFound();
            }

            material.Quantity += request.Amount;
            await _context.SaveChangesAsync();

            return Ok(material);
        }

        // DELETE: api/materials/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteMaterial(int id)
        {
            var material = await _context.Materials.FindAsync(id);
            
            if (material == null)
            {
                return NotFound();
            }

            _context.Materials.Remove(material);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }

    // Классы для запросов (DTO)
    public class CreateMaterialRequest
    {
        public string Name { get; set; } = string.Empty;
        public decimal Quantity { get; set; }
        public string UnitOfMeasure { get; set; } = string.Empty;
        public decimal MinimalStock { get; set; }
    }

    public class UpdateStockRequest
    {
        public decimal Amount { get; set; }
    }
}