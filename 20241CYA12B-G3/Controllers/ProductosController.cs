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
    public class ProductosController : Controller
    {
        private readonly DbContext _context;

        public ProductosController(DbContext context)
        {
            _context = context;
        }

        // GET: Productoes
        [HttpGet]
        public async Task<IActionResult> Index(string? category)
        {
            var productos = _context.Producto!.Include(p => p.Categoria).AsQueryable();
            if (category != null) productos = productos.Where(p => p.Categoria!.Nombre == category);
            return View(await productos.ToListAsync());
        }

        // GET: Productoes/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var producto = await _context.Producto!.Include(p => p.Categoria).FirstOrDefaultAsync(p => p.Id == id);
            return producto == null ? NotFound() : View(producto);
        }

        // GET: Productoes/Create
        [HttpGet]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Create()
        {
            await CargarCategorias();
            return View(new Producto { Stock = 100 });
        }

        // POST: Productoes/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Create([Bind("Nombre,Descripcion,Precio,Foto,Stock,Costo,CategoriaId")] Producto producto)
        {
            // La base requiere texto; la vista muestra un marcador cuando no se cargó una foto.
            ModelState.Remove(nameof(Producto.Foto));
            producto.Foto = producto.Foto?.Trim() ?? string.Empty;
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if (!await _context.Categoria!.AnyAsync(c => c.Id == producto.CategoriaId))
                ModelState.AddModelError(nameof(Producto.CategoriaId), "Elegí una categoría existente.");
            if (producto.Nombre != null)
            {
                producto.Nombre = producto.Nombre.Trim();
                if (await _context.Producto!.AnyAsync(p => p.Nombre == producto.Nombre))
                    ModelState.AddModelError(nameof(Producto.Nombre), "Ya existe un producto con ese nombre.");
            }

            ValidarImportes(producto);
            if (!ModelState.IsValid)
            {
                await CargarCategorias(producto.CategoriaId);
                return View(producto);
            }

            _context.Producto!.Add(producto);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Productoes/Edit/5
        [HttpGet]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Edit(int id)
        {
            var producto = await _context.Producto!.Include(p => p.Categoria).FirstOrDefaultAsync(p => p.Id == id);
            return producto == null ? NotFound() : View(producto);
        }

        // POST: Productoes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Edit(int id, int? stockOriginal,
            [Bind("Descripcion,Precio,Costo,Stock")] Producto datos)
        {
            await using var transaction = await _context.IniciarOperacionCompraAsync();
            var producto = await _context.Producto!.Include(p => p.Categoria).FirstOrDefaultAsync(p => p.Id == id);
            if (producto == null) return NotFound();
            if (stockOriginal != producto.Stock)
            {
                ModelState.Clear();
                ModelState.AddModelError(string.Empty,
                    "El stock cambió desde que abriste el formulario. Revisá el stock actual y volvé a guardar.");
                Response.StatusCode = StatusCodes.Status409Conflict;
                return View(producto);
            }

            ModelState.Remove(nameof(Producto.Nombre));
            ModelState.Remove(nameof(Producto.Foto));
            ValidarImportes(datos);
            if (!ModelState.IsValid) return View(producto);

            producto.Descripcion = datos.Descripcion;
            producto.Precio = datos.Precio;
            producto.Costo = datos.Costo;
            producto.Stock = datos.Stock;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }




        private async Task CargarCategorias(int? seleccionada = null)
        {
            ViewData["CategoriaId"] = new SelectList(
                await _context.Categoria!.OrderBy(c => c.Nombre).ToListAsync(), "Id", "Nombre", seleccionada);
        }

        private void ValidarImportes(Producto producto)
        {
            if (producto.Precio < 0) ModelState.AddModelError(nameof(Producto.Precio), "El precio no puede ser negativo.");
            if (producto.Costo < 0) ModelState.AddModelError(nameof(Producto.Costo), "El costo no puede ser negativo.");
            if (producto.Stock < 0) ModelState.AddModelError(nameof(Producto.Stock), "El stock no puede ser negativo.");
        }

    }
}
