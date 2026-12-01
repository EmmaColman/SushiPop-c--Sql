using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace _20241CYA12B_G3.Models
{
    public abstract class Usuario
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MinLength(5, ErrorMessage = "El nombre debe tener al menos 5 caracteres.")]
        [MaxLength(30, ErrorMessage = "El nombre admite hasta 30 caracteres.")]

        public string Nombre { get; set; }

        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MinLength(5, ErrorMessage = "El apellido debe tener al menos 5 caracteres.")]
        [MaxLength(30, ErrorMessage = "El apellido admite hasta 30 caracteres.")]
        public string Apellido { get; set; }

        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MaxLength(100, ErrorMessage = "La dirección admite hasta 100 caracteres.")]
        [Display(Name = "Dirección")]
        public string Direccion { get; set; }

        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MinLength(10, ErrorMessage = "El teléfono debe tener 10 caracteres.")]
        [MaxLength(10, ErrorMessage = "El teléfono debe tener 10 caracteres.")]
        [Display(Name = "Teléfono")]
        public string Telefono { get; set; }

        [Required(ErrorMessage = "Completá el campo {0}.")]
        [Display(Name = "Fecha de nacimiento")]
        public DateTime FechaNacimiento { get; set; }
       
        [Display(Name = "Fecha de alta")]
        public DateTime FechaAlta { get; set;}
        public bool? Activo { get; set;}
        
        [Display(Name = "Correo electrónico")]
        public string? Email { get; set;}


    }
}
