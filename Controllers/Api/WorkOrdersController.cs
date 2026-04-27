using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Controllers.Api
{
    [Route("api/[controller]")]
    [ApiController]
    public class WorkOrdersController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public WorkOrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/workorders
        // GET: api/workorders?status=active&date=today
        [HttpGet]
        public async Task<ActionResult<IEnumerable<WorkOrder>>> GetWorkOrders(
            [FromQuery] string? status = null,
            [FromQuery] string? date = null)
        {
            var query = _context.WorkOrders
                .Include(wo => wo.Product)
                .Include(wo => wo.ProductionLine)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status))
            {
                if (status.ToLower() == "active")
                {
                    query = query.Where(wo => wo.Status == "Pending" || wo.Status == "InProgress");
                }
                else
                {
                    query = query.Where(wo => wo.Status == status);
                }
            }

            if (date == "today")
            {
                var today = DateTime.Today;
                query = query.Where(wo => wo.StartDate.Date == today);
            }

            return await query.ToListAsync();
        }

        // GET: api/workorders/{id}
        [HttpGet("{id}")]
        public async Task<ActionResult<WorkOrder>> GetWorkOrder(int id)
        {
            var order = await _context.WorkOrders
                .Include(wo => wo.Product)
                .Include(wo => wo.ProductionLine)
                .FirstOrDefaultAsync(wo => wo.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            return order;
        }

        // GET: api/workorders/{id}/details
        [HttpGet("{id}/details")]
        public async Task<ActionResult<OrderDetails>> GetOrderDetails(int id)
        {
            var order = await _context.WorkOrders
                .Include(wo => wo.Product)
                .Include(wo => wo.ProductionLine)
                .FirstOrDefaultAsync(wo => wo.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            // Получаем материалы для продукта
            var materials = await _context.ProductMaterials
                .Include(pm => pm.Material)
                .Where(pm => pm.ProductId == order.ProductId)
                .ToListAsync();

            // Проверяем достаточно ли материалов
            bool hasEnoughMaterials = true;
            var materialStatus = new List<MaterialCheck>();
            
            foreach (var pm in materials)
            {
                bool enough = pm.Material?.Quantity >= pm.QuantityNeeded * order.Quantity;
                if (!enough) hasEnoughMaterials = false;
                
                materialStatus.Add(new MaterialCheck
                {
                    MaterialName = pm.Material?.Name ?? "Unknown",
                    Available = pm.Material?.Quantity ?? 0,
                    Required = pm.QuantityNeeded * order.Quantity,
                    Enough = enough
                });
            }

            return new OrderDetails
            {
                Order = order,
                MaterialsRequired = materialStatus,
                HasEnoughMaterials = hasEnoughMaterials
            };
        }

        // POST: api/workorders
        [HttpPost]
        public async Task<ActionResult<WorkOrder>> PostWorkOrder([FromBody] CreateWorkOrderRequest request)
        {
            var product = await _context.Products.FindAsync(request.ProductId);
            if (product == null)
            {
                return BadRequest("Продукт не найден");
            }

            // Проверка наличия материалов
            var materials = await _context.ProductMaterials
                .Include(pm => pm.Material)
                .Where(pm => pm.ProductId == request.ProductId)
                .ToListAsync();

            foreach (var pm in materials)
            {
                if (pm.Material?.Quantity < pm.QuantityNeeded * request.Quantity)
                {
                    return BadRequest($"Недостаточно материала: {pm.Material?.Name}");
                }
            }

            // Расчет времени производства
            decimal efficiency = 1.0m;
            if (request.ProductionLineId.HasValue)
            {
                var line = await _context.ProductionLines.FindAsync(request.ProductionLineId.Value);
                if (line != null)
                {
                    efficiency = (decimal)line.EfficiencyFactor;
                }
            }

            decimal timePerUnit = product.ProductionTimePerUnit;
            decimal totalMinutes = (request.Quantity * timePerUnit) / efficiency;
            int days = (int)Math.Ceiling(totalMinutes / (8 * 60)); // 8-часовой рабочий день

            var order = new WorkOrder
            {
                ProductId = request.ProductId,
                ProductionLineId = request.ProductionLineId,
                Quantity = request.Quantity,
                StartDate = DateTime.Now,
                EstimatedEndDate = DateTime.Now.AddDays(days),
                Status = "Pending"
            };

            _context.WorkOrders.Add(order);
            await _context.SaveChangesAsync();

            // Обновляем количество материалов (списываем)
            foreach (var pm in materials)
            {
                var material = await _context.Materials.FindAsync(pm.MaterialId);
                if (material != null)
                {
                    material.Quantity -= pm.QuantityNeeded * request.Quantity;
                }
            }

            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetWorkOrder), new { id = order.Id }, order);
        }

        // PUT: api/workorders/{id}/progress
        [HttpPut("{id}/progress")]
        public async Task<IActionResult> UpdateProgress(int id, [FromBody] UpdateProgressRequest request)
        {
            var order = await _context.WorkOrders.FindAsync(id);
            
            if (order == null)
            {
                return NotFound();
            }

            if (request.Percent >= 100)
            {
                order.Status = "Completed";
                if (order.ProductionLineId.HasValue)
                {
                    var line = await _context.ProductionLines.FindAsync(order.ProductionLineId.Value);
                    if (line != null)
                    {
                        line.CurrentWorkOrderId = null;
                    }
                }
            }
            else if (request.Percent > 0 && order.Status == "Pending")
            {
                order.Status = "InProgress";
            }

            await _context.SaveChangesAsync();

            return Ok(new { order.Status, Message = $"Прогресс: {request.Percent}%" });
        }

        // PUT: api/workorders/{id}/cancel
        [HttpPut("{id}/cancel")]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var order = await _context.WorkOrders.FindAsync(id);
            
            if (order == null)
            {
                return NotFound();
            }

            if (order.Status == "Completed")
            {
                return BadRequest("Нельзя отменить завершенный заказ");
            }

            order.Status = "Cancelled";

            // Возвращаем материалы обратно на склад
            var materials = await _context.ProductMaterials
                .Where(pm => pm.ProductId == order.ProductId)
                .ToListAsync();

            foreach (var pm in materials)
            {
                var material = await _context.Materials.FindAsync(pm.MaterialId);
                if (material != null)
                {
                    material.Quantity += pm.QuantityNeeded * order.Quantity;
                }
            }

            await _context.SaveChangesAsync();

            return Ok(order);
        }

        // DELETE: api/workorders/{id}
        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteWorkOrder(int id)
        {
            var order = await _context.WorkOrders.FindAsync(id);
            
            if (order == null)
            {
                return NotFound();
            }

            _context.WorkOrders.Remove(order);
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }

    // DTO классы
    public class CreateWorkOrderRequest
    {
        public int ProductId { get; set; }
        public int Quantity { get; set; }
        public int? ProductionLineId { get; set; }
    }

    public class UpdateProgressRequest
    {
        public int Percent { get; set; }
    }

    public class OrderDetails
    {
        public WorkOrder Order { get; set; }
        public List<MaterialCheck> MaterialsRequired { get; set; }
        public bool HasEnoughMaterials { get; set; }
    }

    public class MaterialCheck
    {
        public string MaterialName { get; set; }
        public decimal Available { get; set; }
        public decimal Required { get; set; }
        public bool Enough { get; set; }
    }
}