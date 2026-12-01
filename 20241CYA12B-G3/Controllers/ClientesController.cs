using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using _20241CYA12B_G3.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace _20241CYA12B_G3.Controllers
{
    public class ClientesController : Controller
    {
        private readonly DbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public ClientesController(DbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Clientes
        [HttpGet]
        [Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> Index()
        {
            var cliente = await BuscarFicha(await _userManager.GetUserAsync(User));
            return cliente == null ? RedirectToAction(nameof(Create)) :
                RedirectToAction(nameof(Details), new { id = cliente.Id });
        }

        // GET: Clientes/Details/5
        [HttpGet]
        [Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> Details(int id)
        {
            var cliente = await BuscarFicha(await _userManager.GetUserAsync(User));
            return cliente == null || cliente.Id != id ? NotFound() : View(cliente);
        }

        // GET: Clientes/Create
        [HttpGet]
        [Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> Create()
        {
            var usuario = await _userManager.GetUserAsync(User);
            if (usuario?.NormalizedEmail == null)
                return Forbid();

            var cliente = await BuscarFicha(usuario);
            return cliente == null ? View() : RedirectToAction(nameof(Index));
        }
        // POST: Clientes/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> Create([Bind("Nombre,Apellido,Direccion,Telefono,FechaNacimiento")] Cliente cliente)
        {
            var usuario = await _userManager.GetUserAsync(User);
            if (usuario?.Email == null || usuario.NormalizedEmail == null)
                return Forbid();

            if (!ModelState.IsValid)
                return View(cliente);

            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if (await BuscarFicha(usuario) != null)
                return RedirectToAction(nameof(Index));

            var ultimo = await _context.Cliente!.MaxAsync(c => (int?)c.NumeroCliente) ?? 4199999;
            cliente.NumeroCliente = ultimo + 1;
            cliente.Email = usuario.Email;
            cliente.Activo = true;
            cliente.FechaAlta = DateTime.Now;

            _context.Cliente.Add(cliente);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Clientes/Edit/5
        [HttpGet]
        [Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> Edit(int id)
        {
            var cliente = await BuscarFicha(await _userManager.GetUserAsync(User));
            return cliente == null || cliente.Id != id ? NotFound() : View(cliente);
        }

        // POST: Clientes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> Edit(int id, string? direccion, string? telefono)
        {
            var cliente = await BuscarFicha(await _userManager.GetUserAsync(User));
            if (cliente == null || cliente.Id != id)
                return NotFound();

            if (string.IsNullOrWhiteSpace(direccion) || direccion.Length > 100)
                ModelState.AddModelError(nameof(Cliente.Direccion), "Ingresá una dirección de hasta 100 caracteres.");
            if (telefono?.Length != 10)
                ModelState.AddModelError(nameof(Cliente.Telefono), "El teléfono debe tener 10 caracteres.");
            if (!ModelState.IsValid) return View(cliente);

            cliente.Direccion = direccion!;
            cliente.Telefono = telefono!;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }




        [HttpGet]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Lista() => View("Index",
            await _context.Cliente!.OrderBy(c => c.NumeroCliente).ToListAsync());

        [HttpPost, ValidateAntiForgeryToken]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> CambiarActivo(int id, bool activo)
        {
            if (!ModelState.IsValid || !Request.Form.ContainsKey("activo"))
                return BadRequest();
            var cliente = await _context.Cliente!.FindAsync(id);
            if (cliente == null) return NotFound();
            cliente.Activo = activo;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Lista));
        }

        private async Task<Cliente?> BuscarFicha(IdentityUser? usuario)
        {
            return usuario?.NormalizedEmail == null ? null : await _context.Cliente!
                .OrderBy(c => c.Id)
                .FirstOrDefaultAsync(c => c.Email != null && c.Email.ToUpper() == usuario.NormalizedEmail);
        }

    }
}
