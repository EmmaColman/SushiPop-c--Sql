using _20241CYA12B_G3.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace _20241CYA12B_G3.Controllers
{
    public class HomeController : Controller
    {
        private readonly DbContext _context;

        public HomeController(DbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult>Index()
        {
          
            var hoy = DateTime.Today;
            var nroDia = Descuento.DiaDeSemana(hoy);

            var nombreDelDia = System.Globalization.CultureInfo.GetCultureInfo("es-ES").DateTimeFormat.GetDayName(hoy.DayOfWeek);

            var descuento = await _context.Descuento.Include(d => d.Producto).FirstOrDefaultAsync(d => d.Dia == nroDia && d.Activo);

            
            
            HomeViewModel homeViewModel = new();

            if (descuento == null)
            {

                homeViewModel.MensajeHero = "Hoy es " + nombreDelDia + " Disfruta del mejor sushi #EnCasa con amigos";

            }
            else
            {

                homeViewModel.NombreDia = nombreDelDia;
                homeViewModel.Descuento = descuento.Porcentaje + " %";
                homeViewModel.Producto = descuento.Producto.Nombre;
                homeViewModel.ProductoId = descuento.ProductoId;
                homeViewModel.MensajeHero = "";
           
            }


            if (nroDia >= 1 && nroDia <= 4)
            {
                homeViewModel.mensajeHorario = "Hoy " + nombreDelDia + " atendemos de 19 a 23 horas";
            }
            else
            {
                homeViewModel.mensajeHorario = "Hoy " + nombreDelDia + " atendemos hasta de 11 a 14 y de 19 a 23 hs";
            }
                
            return View(homeViewModel);

        }

        
        


       

        
    }
}
