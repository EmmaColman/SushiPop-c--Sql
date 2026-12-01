using System.ComponentModel.DataAnnotations;

namespace _20241CYA12B_G3.Models
{
    public class Categoria
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MaxLength(100,ErrorMessage = "El nombre de la categoría admite hasta 100 caracteres.")]
        public string Nombre { get; set; }
        
        [Display(Name = "Descripción")]
        [MaxLength(int.MaxValue)]
        public string Descripcion { get; set;}

        public ICollection<Producto>? Productos { get; set; }

    }
}
