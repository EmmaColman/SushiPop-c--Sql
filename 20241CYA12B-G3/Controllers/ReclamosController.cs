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
    public class ReclamosController : Controller
    {
        private readonly DbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ReclamosController(DbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Reclamos
        [HttpGet, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Index() =>
            View(await _context.Reclamo!.Include(r => r.Pedido).OrderByDescending(r => r.Id).ToListAsync());

        // GET: Reclamos/Details/5
        [HttpGet, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Details(int id)
        {
            var reclamo = await _context.Reclamo!.Include(r => r.Pedido).FirstOrDefaultAsync(r => r.Id == id);
            return reclamo == null ? NotFound() : View(reclamo);
        }

        // GET: Reclamos/Create
        [HttpGet]
        public async Task<IActionResult> Create()
        {
            if (User.IsInRole("EMPLEADO")) return StatusCode(403, "Los empleados no pueden enviar reclamos.");
            var reclamo = new Reclamo();
            if (User.IsInRole("CLIENTE"))
            {
                var usuario = await _userManager.GetUserAsync(User);
                var correo = usuario?.NormalizedEmail;
                var ficha = correo == null ? null : await _context.Cliente!.FirstOrDefaultAsync(
                    c => c.Email != null && c.Email.ToUpper() == correo);
                if (ficha != null)
                {
                    reclamo.NombreCompleto = ficha.Nombre + " " + ficha.Apellido;
                    reclamo.Email = usuario!.Email!;
                    reclamo.Telefono = ficha.Telefono;
                }
            }
            return View(reclamo);
        }


        // POST: Reclamos/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(
            [Bind("NombreCompleto,Email,Telefono,DetalleReclamo")] Reclamo reclamo, int numeroPedido)
        {
            if (User.IsInRole("EMPLEADO")) return StatusCode(403, "Los empleados no pueden enviar reclamos.");
            if (!ModelState.IsValid) return View(reclamo);

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var pedidos = _context.Pedido!.Where(p => p.NroPedido == numeroPedido && p.NroPedido >= 30000);
            if (User.IsInRole("CLIENTE"))
            {
                var correo = (await _userManager.GetUserAsync(User))?.NormalizedEmail;
                if (correo == null) return Forbid();
                pedidos = pedidos.Where(p => p.Carrito!.Cliente!.Email != null &&
                    p.Carrito.Cliente.Email.ToUpper() == correo);
            }

            var pedido = await pedidos.FirstOrDefaultAsync();
            if (pedido == null || await _context.Reclamo!.AnyAsync(r => r.PedidoId == pedido.Id))
            {
                ModelState.AddModelError(nameof(numeroPedido), "No se pudo asociar el reclamo con ese número de pedido.");
                return View(reclamo);
            }

            reclamo.PedidoId = pedido.Id;
            _context.Reclamo!.Add(reclamo);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Create), new { enviado = true });
        }









    }
}
