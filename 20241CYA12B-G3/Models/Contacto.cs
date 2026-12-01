using System.ComponentModel.DataAnnotations;

namespace _20241CYA12B_G3.Models
{
    public class Contacto
    {
        public int Id { get; set; }

        [Display(Name = "Nombre completo")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MaxLength(255, ErrorMessage = "El nombre completo admite hasta 255 caracteres.")]
        public string NombreCompleto { get; set; }

        [Display(Name = "Correo electrónico")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        // [DataType(DataType.Text, ErrorMessage = "Unicamente Texto")]
        // Debemos añadir una validacion para el tipo de Dato?
        public string Email { get; set; }

        [Display(Name = "Teléfono")]
        // [DataType(DataType.Text, ErrorMessage = "Unicamente Texto")]
        [StringLength(10, MinimumLength = 10, ErrorMessage = "El teléfono debe tener 10 caracteres.")]
        public string Telefono { get; set; }

        [Display(Name = "Mensaje")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        [MaxLength(int.MaxValue)]
        public string Mensaje { get; set; }

        [Required(ErrorMessage = "Completá el campo {0}.")]
        // [DefaultValue(false)] Settear valor por default utilizando DataAnnotations.
        // Otra variante es: public bool Leido { get; set;} = true / false.
        public bool Leido { get; set; }
    }
}
