using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace _20241CYA12B_G3.Models
{
    public class Descuento
    {
        // El modelo admite 1 a 7. Lunes a sábado conservan su valor de DayOfWeek.
        public static int DiaDeSemana(DateTime fecha) =>
            fecha.DayOfWeek == DayOfWeek.Sunday ? 7 : (int)fecha.DayOfWeek;

        public static string NombreDia(int dia) => dia >= 1 && dia <= 7
            ? System.Globalization.CultureInfo.GetCultureInfo("es-AR").DateTimeFormat.GetDayName((DayOfWeek)(dia % 7))
            : "Día inválido";

        public int Id { get; set; }

        [Display(Name = "Día")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        [Range(1, 7, ErrorMessage = "Ingresa un número válido entre 1 y 7")]
        public int Dia { get; set;}

        [Display(Name = "Porcentaje")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        [Range(0, 50, ErrorMessage = "El porcentaje máximo permitido es 50%")]
        [DefaultValue(0)]
        public int Porcentaje {  get; set;}

        [Display(Name = "Descuento máximo")]
        [Range(0, 3000, ErrorMessage = "El descuento máximo permitido es $3000")]
        [DefaultValue(1000)]
        public decimal DescuentoMaximo { get; set;}
         
        [Display(Name = "Activo")]
        [Required(ErrorMessage = "Completá el campo {0}.")]
        [DefaultValue(true)]
        public bool Activo { get; set;}
        
        public int ProductoId { get; set; }

        public Producto? Producto { get; set; }
    }
}
