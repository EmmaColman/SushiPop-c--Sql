using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using _20241CYA12B_G3.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

namespace _20241CYA12B_G3.Controllers
{
    public class CategoriasController : Controller
    {
        private readonly DbContext _context;

        public CategoriasController(DbContext context)
        {
            _context = context;
        }

        // GET: Categorias
        public async Task<IActionResult> Index()
        {
              return _context.Categoria != null ? 
                          View(await _context.Categoria.ToListAsync()) :
                          Problem("Entity set 'DbContext.Categoria'  is null.");
        }

    // GET: Categorias/Details/5
    public async Task<IActionResult> Details(int? id)
        {
            if (id == null || _context.Categoria == null)
            {
                return NotFound();
            }

            var categoria = await _context.Categoria
                .FirstOrDefaultAsync(m => m.Id == id);
            if (categoria == null)
            {
                return NotFound();
            }

            return View(categoria);
        }

        // GET: Categorias/Create
        [Authorize(Roles = "EMPLEADO")]
        public IActionResult Create()
        {
           

            return View();
        }

        // POST: Categorias/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Create([Bind("Nombre,Descripcion")] Categoria categoria)
        {
            ModelState.Remove(nameof(Categoria.Descripcion));
            if (!ModelState.IsValid) return View(categoria);
            categoria.Nombre = categoria.Nombre.Trim();
            categoria.Descripcion ??= string.Empty;

            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if (await _context.Categoria!.AnyAsync(c => c.Nombre == categoria.Nombre))
            {
                ModelState.AddModelError(nameof(Categoria.Nombre), "Ya existe una categoría con ese nombre.");
                return View(categoria);
            }
            _context.Categoria.Add(categoria);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

    // GET: Categorias/Edit/5
        [HttpGet]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Edit(int id)
        {
            var categoria = await _context.Categoria!.FindAsync(id);
            return categoria == null ? NotFound() : View(categoria);
        }

        // POST: Categorias/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Edit(int id, string? descripcion)
        {
            var categoria = await _context.Categoria!.FindAsync(id);
            if (categoria == null) return NotFound();

            categoria.Descripcion = descripcion ?? string.Empty;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }

    // GET: Categorias/Delete/5
        [HttpGet]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Delete(int id)
        {
            var categoria = await _context.Categoria!.FindAsync(id);
            if (categoria == null) return NotFound();
            if (await _context.Producto!.AnyAsync(p => p.CategoriaId == id))
                return Conflict("La categoría contiene productos.");
            return View(categoria);
        }

        // POST: Categorias/Delete/5
        [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> DeleteConfirmed(int id)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var categoria = await _context.Categoria!.FindAsync(id);
            if (categoria == null) return NotFound();
            if (await _context.Producto!.AnyAsync(p => p.CategoriaId == id))
                return Conflict("La categoría contiene productos.");

            _context.Categoria.Remove(categoria);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }


    }
}
