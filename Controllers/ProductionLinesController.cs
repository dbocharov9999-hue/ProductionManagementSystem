using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProductionManagementSystem.Data;
using ProductionManagementSystem.Models;

namespace ProductionManagementSystem.Controllers
{
    public class ProductionLinesController : Controller
    {
        private readonly ApplicationDbContext _context;

        public ProductionLinesController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: ProductionLines
        public async Task<IActionResult> Index()
        {
            var lines = await _context.ProductionLines
                .Include(pl => pl.CurrentWorkOrder)
                .ThenInclude(wo => wo.Product)
                .ToListAsync();
            return View(lines);
        }

        // GET: ProductionLines/Create
        public IActionResult Create()
        {
            return View();
        }

        // POST: ProductionLines/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("Name,EfficiencyFactor")] ProductionLine line)
        {
            if (ModelState.IsValid)
            {
                line.Status = "Stopped";
                _context.Add(line);
                await _context.SaveChangesAsync();
                return RedirectToAction(nameof(Index));
            }
            return View(line);
        }

        // POST: ProductionLines/Start/{id}
        [HttpPost]
        public async Task<IActionResult> StartLine(int id)
        {
            var line = await _context.ProductionLines.FindAsync(id);
            if (line != null)
            {
                line.Status = "Active";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: ProductionLines/Stop/{id}
        [HttpPost]
        public async Task<IActionResult> StopLine(int id)
        {
            var line = await _context.ProductionLines.FindAsync(id);
            if (line != null)
            {
                line.Status = "Stopped";
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: ProductionLines/UpdateEfficiency/{id}
        [HttpPost]
        public async Task<IActionResult> UpdateEfficiency(int id, float efficiency)
        {
            if (efficiency < 0.5f || efficiency > 2.0f)
            {
                TempData["Error"] = "Эффективность должна быть от 0.5 до 2.0";
                return RedirectToAction(nameof(Index));
            }

            var line = await _context.ProductionLines.FindAsync(id);
            if (line != null)
            {
                line.EfficiencyFactor = efficiency;
                await _context.SaveChangesAsync();
                TempData["Success"] = $"Эффективность линии {line.Name} изменена на {efficiency}";
            }
            return RedirectToAction(nameof(Index));
        }

        // POST: ProductionLines/Delete/{id}
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var line = await _context.ProductionLines.FindAsync(id);
            if (line != null)
            {
                _context.ProductionLines.Remove(line);
                await _context.SaveChangesAsync();
            }
            return RedirectToAction(nameof(Index));
        }

        // GET: ProductionLines/Schedule/{id}
        public async Task<IActionResult> Schedule(int id)
        {
            var line = await _context.ProductionLines.FindAsync(id);
            if (line == null)
            {
                return NotFound();
            }

            var schedule = await _context.WorkOrders
                .Where(wo => wo.ProductionLineId == id)
                .Include(wo => wo.Product)
                .OrderBy(wo => wo.StartDate)
                .ToListAsync();

            ViewBag.LineName = line.Name;
            return View(schedule);
        }
    }
}