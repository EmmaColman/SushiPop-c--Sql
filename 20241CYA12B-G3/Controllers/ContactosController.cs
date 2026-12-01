using Microsoft.AspNetCore.Identity;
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
    public class ContactosController : Controller
    {
        private readonly DbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ContactosController(DbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Contactos
        [HttpGet, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Index() =>
            View(await _context.Contacto!.Where(c => !c.Leido).OrderBy(c => c.Id).ToListAsync());

        // GET: Contactos/Details/5
        [HttpGet, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Details(int id)
        {
            var contacto = await _context.Contacto!.FindAsync(id);
            return contacto == null || !contacto.Leido ? NotFound() : View(contacto);
        }

        // GET: Contactos/Create

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            if (User.IsInRole("EMPLEADO")) return StatusCode(403, "Los empleados no pueden enviar mensajes.");
            var contacto = new Contacto();
            await PrecargarCliente(contacto);
            return View(contacto);
        }

        // POST: Contactos/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create([Bind("NombreCompleto,Email,Telefono,Mensaje")] Contacto contacto)
        {
            if (User.IsInRole("EMPLEADO")) return StatusCode(403, "Los empleados no pueden enviar mensajes.");
            if (string.IsNullOrWhiteSpace(contacto.Telefono)) ModelState.Remove(nameof(Contacto.Telefono));
            if (!ModelState.IsValid) return View(contacto);
            contacto.Leido = false;
            contacto.Telefono ??= string.Empty;
            _context.Contacto!.Add(contacto);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Create), new { enviado = true });
        }

        // GET: Contactoes/Edit/5


        // POST: Contactoes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.


        // GET: Contactoes/Delete/5


        // POST: Contactoes/Delete/5

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Abrir(int id)
        {
            var contacto = await _context.Contacto!.FindAsync(id);
            if (contacto == null) return NotFound();
            contacto.Leido = true;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Details), new { id });
        }

        private async Task PrecargarCliente(Contacto contacto)
        {
            if (!User.IsInRole("CLIENTE")) return;
            var usuario = await _userManager.GetUserAsync(User);
            if (usuario?.NormalizedEmail == null) return;
            var ficha = await _context.Cliente!.FirstOrDefaultAsync(
                c => c.Email != null && c.Email.ToUpper() == usuario.NormalizedEmail);
            if (ficha == null) return;
            contacto.NombreCompleto = ficha.Nombre + " " + ficha.Apellido;
            contacto.Email = usuario.Email!;
            contacto.Telefono = ficha.Telefono;
        }

    }
}
