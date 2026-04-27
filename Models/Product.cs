using System.ComponentModel.DataAnnotations;

namespace ProductionManagementSystem.Models
{
    public class Product
    {
        public int Id { get; set; }
        
        [Required(ErrorMessage = "Название обязательно")]
        public string Name { get; set; } = string.Empty;
        
        public string Description { get; set; } = string.Empty;
        public string Specifications { get; set; } = string.Empty;
        public string Category { get; set; } = string.Empty;
        public int MinimalStock { get; set; }
        public int ProductionTimePerUnit { get; set; }
        
        public ICollection<ProductMaterial>? ProductMaterials { get; set; }
        public ICollection<WorkOrder>? WorkOrders { get; set; }
    }
}