using System.ComponentModel.DataAnnotations;

namespace _20241CYA12B_G3.Models
{
    public class Reclamo
    {
        public int Id { get; set; }

        [Display(Name = "Nombre completo")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MaxLength(255, ErrorMessage = "El nombre completo admite hasta 255 caracteres.")]
        public string NombreCompleto { get; set; }

        [Display(Name = "Correo electrónico")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        // Debemos añadir una validacion para el tipo de Dato?
        public string Email { get; set; }

        [Display(Name = "Teléfono")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "El teléfono debe tener 10 caracteres.")]
        public string Telefono { get; set; }

        [Display(Name = "Detalle")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MinLength(50, ErrorMessage = "El reclamo debe tener al menos 50 caracteres.")]
        public string DetalleReclamo { get; set; }

        [Display(Name = "Número de pedido")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        // Debemos añadir una validacion para el tipo de Dato?
        public int PedidoId { get; set; }
        public Pedido? Pedido { get; set; }
    }
}
