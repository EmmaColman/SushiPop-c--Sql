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
    public class ReservasController : Controller
    {
        private static readonly string[] Locales = { "Palermo", "Recoleta", "Belgrano", "Caballito" };
        private readonly DbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ReservasController(DbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Reservas
        [HttpGet, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Index() => View(await _context.Reserva!
            .Include(r => r.Cliente).OrderBy(r => r.FechaHora).ToListAsync());



        // GET: Reservas/Create
        [HttpGet, Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> Create(string? local)
        {
            var cliente = await BuscarCliente();
            if (cliente == null) return Forbid();
            ViewData["Locales"] = Locales;
            return View(new Reserva
            {
                Local = Locales.Contains(local) ? local! : string.Empty,
                FechaHora = DateTime.Today.AddHours(DateTime.Now.Hour + 1),
                Nombre = cliente.Nombre,
                Apellido = cliente.Apellido
            });
        }

        // POST: Reservas/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> Create(string? local, DateTime? fechaHora)
        {
            ViewData["Locales"] = Locales;
            if (local == null || !Locales.Contains(local))
                ModelState.AddModelError(nameof(Reserva.Local), "Elegí un local.");
            if (!fechaHora.HasValue)
                ModelState.AddModelError(nameof(Reserva.FechaHora), "Ingresá una fecha y hora.");
            else if (fechaHora.Value <= DateTime.Now || fechaHora.Value.Date == DateTime.MaxValue.Date)
                ModelState.AddModelError(nameof(Reserva.FechaHora), "Elegí una fecha y hora futura válida.");

            var cliente = await BuscarCliente();
            if (cliente == null) return Forbid();
            var reserva = new Reserva
            {
                Local = local ?? string.Empty,
                FechaHora = fechaHora ?? default,
                ClienteId = cliente.Id,
                Nombre = cliente.Nombre,
                Apellido = cliente.Apellido,
                Confirmada = false
            };
            if (!ModelState.IsValid) return View(reserva);

            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var dia = reserva.FechaHora.Date;
            var siguiente = dia.AddDays(1);
            if (await _context.Reserva!.AnyAsync(r => r.ClienteId == cliente.Id &&
                r.FechaHora >= dia && r.FechaHora < siguiente))
            {
                ModelState.AddModelError(nameof(Reserva.FechaHora), "Ya tenés una reserva para ese día.");
                return View(reserva);
            }

            _context.Reserva.Add(reserva);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            TempData["ReservaCreada"] = "Tu reserva se registró y está pendiente de confirmación.";
            return RedirectToAction(nameof(Create));
        }

        private async Task<Cliente?> BuscarCliente()
        {
            var usuario = await _userManager.GetUserAsync(User);
            if (usuario?.NormalizedEmail == null) return null;
            return await _context.Cliente!.FirstOrDefaultAsync(
                c => c.Email != null && c.Email.ToUpper() == usuario.NormalizedEmail);
        }

        // GET: Reservas/Edit/5
        [HttpGet, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Edit(int id)
        {
            var reserva = await _context.Reserva!.FindAsync(id);
            return reserva == null ? NotFound() : View(reserva);
        }

        // POST: Reservas/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Edit(int id, bool confirmada)
        {
            if (!ModelState.IsValid || !confirmada) return BadRequest();
            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var reserva = await _context.Reserva!.FindAsync(id);
            if (reserva == null) return NotFound();
            if (reserva.Confirmada == true) return Conflict("La reserva ya fue confirmada.");

            reserva.Confirmada = true;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }





    }
}
