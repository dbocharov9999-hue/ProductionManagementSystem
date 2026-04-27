using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Controllers
{
    public class WorkOrdersController : Controller
    {
        private readonly ApplicationDbContext _context;

        public WorkOrdersController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: WorkOrders
        public async Task<IActionResult> Index(string? status)
        {
            var query = _context.WorkOrders
                .Include(wo => wo.Product)
                .Include(wo => wo.ProductionLine)
                .AsQueryable();

            if (!string.IsNullOrEmpty(status) && status != "all")
            {
                if (status == "active")
                {
                    query = query.Where(wo => wo.Status == "Pending" || wo.Status == "InProgress");
                }
                else
                {
                    query = query.Where(wo => wo.Status == status);
                }
            }

            var orders = await query.ToListAsync();
            
            ViewBag.SelectedStatus = status;
            return View(orders);
        }

        // GET: WorkOrders/Create
        public async Task<IActionResult> Create()
        {
            ViewBag.Products = await _context.Products.ToListAsync();
            ViewBag.Lines = await _context.ProductionLines
                .Where(pl => pl.Status == "Active")
                .ToListAsync();
            return View();
        }

        // POST: WorkOrders/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int productId, int quantity, int? productionLineId)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return NotFound("Продукт не найден");
            }

            // Проверка материалов
            var materials = await _context.ProductMaterials
                .Include(pm => pm.Material)
                .Where(pm => pm.ProductId == productId)
                .ToListAsync();

            var insufficientMaterials = new List<string>();
            foreach (var pm in materials)
            {
                if (pm.Material.Quantity < pm.QuantityNeeded * quantity)
                {
                    insufficientMaterials.Add($"{pm.Material.Name} (нужно {pm.QuantityNeeded * quantity}, доступно {pm.Material.Quantity})");
                }
            }

            if (insufficientMaterials.Any())
            {
                TempData["Error"] = $"Недостаточно материалов: {string.Join(", ", insufficientMaterials)}";
                return RedirectToAction(nameof(Create));
            }

            // Расчет времени
            decimal efficiency = 1.0m;
            if (productionLineId.HasValue)
            {
                var line = await _context.ProductionLines.FindAsync(productionLineId.Value);
                if (line != null)
                {
                    efficiency = (decimal)line.EfficiencyFactor;
                }
            }

            decimal totalMinutes = (quantity * product.ProductionTimePerUnit) / efficiency;
            int days = (int)Math.Ceiling(totalMinutes / (8 * 60));

            var order = new WorkOrder
            {
                ProductId = productId,
                ProductionLineId = productionLineId,
                Quantity = quantity,
                StartDate = DateTime.Now,
                EstimatedEndDate = DateTime.Now.AddDays(days),
                Status = "Pending"
            };

            _context.WorkOrders.Add(order);
            await _context.SaveChangesAsync();

            // Списание материалов
            foreach (var pm in materials)
            {
                var material = await _context.Materials.FindAsync(pm.MaterialId);
                material.Quantity -= pm.QuantityNeeded * quantity;
            }

            // Если назначена линия
            if (productionLineId.HasValue)
            {
                var line = await _context.ProductionLines.FindAsync(productionLineId.Value);
                if (line != null && line.CurrentWorkOrderId == null)
                {
                    line.CurrentWorkOrderId = order.Id;
                    order.Status = "InProgress";
                }
            }

            await _context.SaveChangesAsync();

            TempData["Success"] = $"Заказ #{order.Id} создан. Расчетное время: {days} дней";
            return RedirectToAction(nameof(Index));
        }

        // POST: WorkOrders/Start/{id}
        [HttpPost]
        public async Task<IActionResult> StartOrder(int id)
        {
            var order = await _context.WorkOrders
                .Include(wo => wo.Product)
                .FirstOrDefaultAsync(wo => wo.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status != "Pending")
            {
                TempData["Error"] = "Заказ уже в работе или завершен";
                return RedirectToAction(nameof(Index));
            }

            // Ищем свободную линию
            var freeLine = await _context.ProductionLines
                .FirstOrDefaultAsync(pl => pl.Status == "Active" && pl.CurrentWorkOrderId == null);

            if (freeLine == null)
            {
                TempData["Error"] = "Нет свободных активных линий";
                return RedirectToAction(nameof(Index));
            }

            order.Status = "InProgress";
            freeLine.CurrentWorkOrderId = order.Id;
            await _context.SaveChangesAsync();

            TempData["Success"] = $"Заказ #{order.Id} запущен на линии {freeLine.Name}";
            return RedirectToAction(nameof(Index));
        }

        // POST: WorkOrders/Complete/{id}
        [HttpPost]
        public async Task<IActionResult> CompleteOrder(int id)
        {
            var order = await _context.WorkOrders.FindAsync(id);
            if (order == null)
            {
                return NotFound();
            }

            order.Status = "Completed";
            
            if (order.ProductionLineId.HasValue)
            {
                var line = await _context.ProductionLines.FindAsync(order.ProductionLineId.Value);
                if (line != null)
                {
                    line.CurrentWorkOrderId = null;
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Заказ #{order.Id} завершен!";
            return RedirectToAction(nameof(Index));
        }

        // POST: WorkOrders/Cancel/{id}
        [HttpPost]
        public async Task<IActionResult> CancelOrder(int id)
        {
            var order = await _context.WorkOrders
                .Include(wo => wo.Product)
                .FirstOrDefaultAsync(wo => wo.Id == id);

            if (order == null)
            {
                return NotFound();
            }

            if (order.Status == "Completed")
            {
                TempData["Error"] = "Нельзя отменить завершенный заказ";
                return RedirectToAction(nameof(Index));
            }

            order.Status = "Cancelled";

            // Возврат материалов
            var materials = await _context.ProductMaterials
                .Where(pm => pm.ProductId == order.ProductId)
                .ToListAsync();

            foreach (var pm in materials)
            {
                var material = await _context.Materials.FindAsync(pm.MaterialId);
                material.Quantity += pm.QuantityNeeded * order.Quantity;
            }

            if (order.ProductionLineId.HasValue)
            {
                var line = await _context.ProductionLines.FindAsync(order.ProductionLineId.Value);
                if (line != null && line.CurrentWorkOrderId == id)
                {
                    line.CurrentWorkOrderId = null;
                }
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"Заказ #{order.Id} отменен, материалы возвращены на склад";
            return RedirectToAction(nameof(Index));
        }
    }
}