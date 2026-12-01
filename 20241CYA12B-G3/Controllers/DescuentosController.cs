using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using _20241CYA12B_G3.Models;
using Microsoft.AspNetCore.Authorization;

namespace _20241CYA12B_G3.Controllers
{
    [Authorize(Roles = "EMPLEADO")]
    public class DescuentosController : Controller
    {
        private readonly DbContext _context;

        public DescuentosController(DbContext context)
        {
            _context = context;
        }

        // GET: Descuentos
        [HttpGet]
        public async Task<IActionResult> Index() =>
            View(await _context.Descuento!.Include(d => d.Producto).OrderBy(d => d.Dia).ToListAsync());

        // GET: Descuentos/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var descuento = await _context.Descuento!.Include(d => d.Producto).FirstOrDefaultAsync(d => d.Id == id);
            return descuento == null ? NotFound() : View(descuento);
        }

        // GET: Descuentos/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            await CargarProductos();
            return View(new Descuento { DescuentoMaximo = 1000m, Activo = true });
        }

        // POST: Descuentos/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("ProductoId,Dia,Porcentaje,Activo")] Descuento descuento, decimal? descuentoMaximo)
        {
            descuento.DescuentoMaximo = descuentoMaximo ?? 1000m;
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            await ValidarDescuento(descuento);
            if (!ModelState.IsValid)
            {
                await CargarProductos(descuento.ProductoId);
                return View(descuento);
            }

            _context.Descuento!.Add(descuento);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Descuentos/Edit/5
        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var descuento = await _context.Descuento!.FindAsync(id);
            if (descuento == null) return NotFound();
            await CargarProductos(descuento.ProductoId);
            return View(descuento);
        }

        // POST: Descuentos/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id,
            [Bind("ProductoId,Dia,Porcentaje,Activo")] Descuento datos, decimal? descuentoMaximo)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var descuento = await _context.Descuento!.FindAsync(id);
            if (descuento == null) return NotFound();

            datos.Id = id;
            datos.DescuentoMaximo = descuentoMaximo ?? 1000m;
            await ValidarDescuento(datos);
            if (!ModelState.IsValid)
            {
                await CargarProductos(datos.ProductoId);
                return View(datos);
            }

            descuento.ProductoId = datos.ProductoId;
            descuento.Dia = datos.Dia;
            descuento.Porcentaje = datos.Porcentaje;
            descuento.DescuentoMaximo = datos.DescuentoMaximo;
            descuento.Activo = datos.Activo;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }




        private async Task ValidarDescuento(Descuento descuento)
        {
            if (descuento.DescuentoMaximo < 0m || descuento.DescuentoMaximo > 3000m)
                ModelState.AddModelError(nameof(Descuento.DescuentoMaximo), "Ingresá un tope de 0 a 3000.");
            if (!await _context.Producto!.AnyAsync(p => p.Id == descuento.ProductoId))
                ModelState.AddModelError(nameof(Descuento.ProductoId), "Elegí un producto existente.");
            if (descuento.Activo && await _context.Descuento!.AnyAsync(
                d => d.Id != descuento.Id && d.Dia == descuento.Dia && d.Activo))
                ModelState.AddModelError(nameof(Descuento.Dia), "Ya hay un descuento activo para ese día.");
        }

        private async Task CargarProductos(int? seleccionado = null) =>
            ViewData["ProductoId"] = new SelectList(await _context.Producto!.OrderBy(p => p.Nombre).ToListAsync(),
                "Id", "Nombre", seleccionado);

    }
}
