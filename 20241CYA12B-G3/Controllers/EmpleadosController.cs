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

namespace _20241CYA12B_G3.Controllers
{
    public class EmpleadosController : Controller
    {
        private readonly DbContext _context;
        private readonly UserManager<IdentityUser> _userManager;


        public EmpleadosController(DbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }


        // GET: Empleados
        [HttpGet, Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Index() => View(await _context.Empleado!.OrderBy(e => e.Legajo).ToListAsync());

        // GET: Empleados/Details/5
        [HttpGet, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Details(int id)
        {
            var empleado = await BuscarFichaPropia();
            return empleado == null || empleado.Id != id ? NotFound() : View(empleado);
        }

        // GET: Empleados/Create
        [HttpGet, Authorize(Roles = "ADMIN")]
        public IActionResult Create() => View();

        // POST: Empleados/Create
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> Create(
            [Bind("Nombre,Apellido,Direccion,Telefono,FechaNacimiento,Email")] Empleado empleado,
            string? claveInicial)
        {
            if (string.IsNullOrWhiteSpace(empleado.Email) ||
                !new System.ComponentModel.DataAnnotations.EmailAddressAttribute().IsValid(empleado.Email))
                ModelState.AddModelError(nameof(Empleado.Email), "Ingresá un correo válido.");
            if (string.IsNullOrEmpty(claveInicial))
                ModelState.AddModelError(nameof(claveInicial), "Ingresá una contraseña inicial.");
            if (!ModelState.IsValid) return View(empleado);

            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            var usuario = new IdentityUser { UserName = empleado.Email, Email = empleado.Email };
            var resultado = await _userManager.CreateAsync(usuario, claveInicial!);
            if (resultado.Succeeded)
                resultado = await _userManager.AddToRoleAsync(usuario, "EMPLEADO");
            if (!resultado.Succeeded)
            {
                foreach (var error in resultado.Errors)
                    ModelState.AddModelError(string.Empty, error.Description);
                return View(empleado);
            }

            await GuardarFicha(empleado, empleado.Email!);
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        // GET: Empleados/Edit/5
        [HttpGet, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Edit(int id)
        {
            var empleado = await BuscarFichaPropia();
            return empleado == null || empleado.Id != id ? NotFound() : View(empleado);
        }

        // POST: Empleados/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Edit(int id, string? direccion, string? telefono)
        {
            var empleado = await BuscarFichaPropia();
            if (empleado == null || empleado.Id != id) return NotFound();
            if (string.IsNullOrWhiteSpace(direccion) || direccion.Length > 100)
                ModelState.AddModelError(nameof(Empleado.Direccion), "Ingresá una dirección de hasta 100 caracteres.");
            if (telefono?.Length != 10)
                ModelState.AddModelError(nameof(Empleado.Telefono), "El teléfono debe tener 10 caracteres.");
            if (!ModelState.IsValid) return View(empleado);

            empleado.Direccion = direccion!;
            empleado.Telefono = telefono!;
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(MiFicha));
        }




        [HttpGet, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> MiFicha()
        {
            var empleado = await BuscarFichaPropia();
            return empleado == null ? RedirectToAction(nameof(CompletarFicha)) :
                RedirectToAction(nameof(Details), new { id = empleado.Id });
        }

        [HttpGet, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> CompletarFicha() =>
            await BuscarFichaPropia() == null ? View("Create") : RedirectToAction(nameof(MiFicha));

        [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> CompletarFicha(
            [Bind("Nombre,Apellido,Direccion,Telefono,FechaNacimiento")] Empleado empleado)
        {
            var usuario = await _userManager.GetUserAsync(User);
            if (usuario?.Email == null) return Forbid();
            if (!ModelState.IsValid) return View("Create", empleado);

            await using var transaction = await _context.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable);
            if (await BuscarFichaPropia() != null) return RedirectToAction(nameof(MiFicha));
            await GuardarFicha(empleado, usuario.Email);
            await transaction.CommitAsync();
            return RedirectToAction(nameof(MiFicha));
        }

        private async Task<Empleado?> BuscarFichaPropia()
        {
            var usuario = await _userManager.GetUserAsync(User);
            return usuario?.NormalizedEmail == null ? null : await _context.Empleado!.FirstOrDefaultAsync(
                e => e.Email != null && e.Email.ToUpper() == usuario.NormalizedEmail);
        }

        private async Task GuardarFicha(Empleado empleado, string correo)
        {
            var maximo = await _context.Empleado!.MaxAsync(e => e.Legajo) ?? 98999;
            empleado.Legajo = maximo + 1;
            empleado.Email = correo;
            empleado.Activo = true;
            empleado.FechaAlta = DateTime.Now;
            _context.Empleado!.Add(empleado);
            await _context.SaveChangesAsync();
        }

    }
}
