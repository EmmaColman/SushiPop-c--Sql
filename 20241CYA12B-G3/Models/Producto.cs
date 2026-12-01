using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace _20241CYA12B_G3.Models
{
    public class Producto
    {
        public int Id { get; set; }

        [Display(Name = "Nombre")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MaxLength(100,ErrorMessage ="El nombre admite hasta 100 caracteres.")]
        public string Nombre { get; set; }

        [Display(Name = "Descripción")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MinLength(20, ErrorMessage = "La descripción debe tener al menos 20 caracteres.")]
        [MaxLength(250, ErrorMessage = "La descripción admite hasta 250 caracteres.")]
        public string Descripcion { get; set; }

        [Display(Name = "Precio")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        public decimal Precio { get; set; }

        [Display(Name = "Foto")]
        public string Foto { get; set; }

        [Display(Name = "Stock")]
        [DefaultValue(100)]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        public int Stock { get; set; }

        [Display(Name = "Costo")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        public decimal Costo { get; set; }

        [Display(Name = "Categoría")]
        public int CategoriaId { get; set; }

        [Display(Name = "Categoría")]
        public Categoria? Categoria { get; set; }

        public ICollection<Descuento>? Descuentos { get; set; } 
    
        public ICollection<CarritoItem>? CarritoItems { get; set; }
    }
}
