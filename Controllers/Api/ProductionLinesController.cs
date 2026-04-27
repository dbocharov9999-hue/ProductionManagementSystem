using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class ProductionLinesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public ProductionLinesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/productionlines
        // GET: api/productionlines?available=true
        [HttpGet]
        public async Task<ActionResult<IEnumerable<ProductionLine>>> GetProductionLines([FromQuery] bool available = false)
        {
            var query = _context.ProductionLines.AsQueryable();

            if (available)
            {
                query = query.Where(pl => pl.Status == "Active" && pl.CurrentWorkOrderId == null);
            }

            return await query.ToListAsync();
        }

        // GET: api/productionlines/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<ProductionLine>> GetProductionLine(int id)
        {
            var line = await _context.ProductionLines.FindAsync(id);

            if (line == null)
            {
                return NotFound();
            }

            return line;
        }

        // GET: api/productionlines/{id}/schedule
        [HttpGet("{id}/schedule")]
        public async Task<ActionResult<IEnumerable<WorkOrder>>> GetLineSchedule(int id)
        {
            var line = await _context.ProductionLines.FindAsync(id);
            
            if (line == null)
            {
                return NotFound();
            }

            var schedule = await _context.WorkOrders
                .Where(wo => wo.ProductionLineId == id)
                .OrderBy(wo => wo.StartDate)
                .Include(wo => wo.Product)
                .ToListAsync();

            return schedule;
        }

        // POST: api/productionlines
        [HttpPost]
        public async Task<ActionResult<ProductionLine>> PostProductionLine([FromBody] CreateProductionLineRequest request)
        {
            var line = new ProductionLine
            {
                Name = request.Name,
                Status = "Stopped",
                EfficiencyFactor = request.EfficiencyFactor,
                CurrentWorkOrderId = null
            };

            _context.ProductionLines.Add(line);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetProductionLine), new { id = line.Id }, line);
        }

        // PUT: api/productionlines/{id}/status
        [HttpPut("{id}/status")]
        public async Task<IActionResult> UpdateStatus(int id, [FromBody] UpdateStatusRequest request)
        {
            var line = await _context.ProductionLines.FindAsync(id);
            
            if (line == null)
            {
                return NotFound();
            }

            line.Status = request.Status;
            await _context.SaveChangesAsync();

            return Ok(line);
        }

        // PUT: api/productionlines/{id}/efficiency
        [HttpPut("{id}/efficiency")]
        public async Task<IActionResult> UpdateEfficiency(int id, [FromBody] UpdateEfficiencyRequest request)
        {
            var line = await _context.ProductionLines.FindAsync(id);
            
            if (line == null)
            {
                return NotFound();
            }

            if (request.EfficiencyFactor < 0.5f || request.EfficiencyFactor > 2.0f)
            {
                return BadRequest("Коэффициент эффективности должен быть от 0.5 до 2.0");
            }

            line.EfficiencyFactor = request.EfficiencyFactor;
            await _context.SaveChangesAsync();

            return Ok(line);
        }

        // POST: api/productionlines/{id}/assign/{orderId}
        [HttpPost("{id}/assign/{orderId}")]
        public async Task<IActionResult> AssignOrder(int id, int orderId)
        {
            var line = await _context.ProductionLines.FindAsync(id);
            if (line == null)
            {
                return NotFound("Линия не найдена");
            }

            var order = await _context.WorkOrders.FindAsync(orderId);
            if (order == null)
            {
                return NotFound("Заказ не найден");
            }

            if (line.Status != "Active")
            {
                return BadRequest("Линия не активна");
            }

            if (line.CurrentWorkOrderId != null)
            {
                return BadRequest("На линии уже выполняется заказ");
            }

            line.CurrentWorkOrderId = orderId;
            order.ProductionLineId = id;
            order.Status = "InProgress";

            await _context.SaveChangesAsync();

            return Ok(new { line, order });
        }

        // POST: api/productionlines/{id}/complete
        [HttpPost("{id}/complete")]
        public async Task<IActionResult> CompleteCurrentOrder(int id)
        {
            var line = await _context.ProductionLines
                .Include(pl => pl.CurrentWorkOrder)
                .FirstOrDefaultAsync(pl => pl.Id == id);

            if (line == null)
            {
                return NotFound("Линия не найдена");
            }

            if (line.CurrentWorkOrderId == null)
            {
                return BadRequest("На линии нет активного заказа");
            }

            var order = line.CurrentWorkOrder;
            order.Status = "Completed";
            line.CurrentWorkOrderId = null;

            await _context.SaveChangesAsync();

            return Ok(new { message = "Заказ завершен", order });
        }

        // DELETE: api/productionlines/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteProductionLine(int id)
        {
            var line = await _context.ProductionLines.FindAsync(id);
            
            if (line == null)
            {
                return NotFound();
            }

            _context.ProductionLines.Remove(line);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }

    // DTO классы
    public class CreateProductionLineRequest
    {
        public string Name { get; set; } = string.Empty;
        public float EfficiencyFactor { get; set; } = 1.0f;
    }

    public class UpdateStatusRequest
    {
        public string Status { get; set; } = string.Empty;
    }

    public class UpdateEfficiencyRequest
    {
        public float EfficiencyFactor { get; set; }
    }
}