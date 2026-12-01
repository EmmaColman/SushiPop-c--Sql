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
    [Authorize(Roles = "CLIENTE,EMPLEADO")]
    public class PedidosController : Controller
    {
        private readonly DbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public PedidosController(DbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }
        // Crear pedido en estado Sin confirmar
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> CrearPedido(int idCarrito)
        {
            await using var transaction = await _context.IniciarOperacionCompraAsync();
            var carrito = await BuscarCarritoPropio(idCarrito);
            if (carrito == null)
                return NotFound();

            var existente = await _context.Pedido!.FirstOrDefaultAsync(p => p.CarritoId == carrito.Id);
            if (existente != null)
                return RedirectToAction(nameof(Details), new { id = existente.Id });

            if (carrito.Procesado != false || carrito.Cancelado != false || !carrito.CarritoItems!.Any(i => i.Cantidad > 0))
                return BadRequest("El carrito debe estar activo y contener productos.");

            if (!await _context.PuedeComprarAsync(carrito.ClienteId))
                return BadRequest("Tenés un pedido pendiente o alcanzaste el límite diario.");

            var detalle = await CalcularDetalle(carrito);
            var ultimoNumero = await _context.Pedido.Where(p => p.NroPedido >= 30000).MaxAsync(p => (int?)p.NroPedido);
            var pedido = new Pedido
            {
                CarritoId = carrito.Id,
                // Conserva los números anteriores y toma el siguiente múltiplo de cinco disponible.
                NroPedido = ultimoNumero.HasValue ? ultimoNumero.Value - ultimoNumero.Value % 5 + 5 : 30000,
                FechaCompra = DateTime.Now,
                Estado = 1,
                Subtotal = detalle.Subtotal,
                GastoEnvio = detalle.GastoEnvio,
                Total = detalle.Total
            };

            _context.Pedido.Add(pedido);
            carrito.Procesado = true;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> HacerPedido(int idCarrito)
        {
            var carrito = await BuscarCarritoPropio(idCarrito);
            if (carrito == null)
                return NotFound();

            if (carrito.Procesado != false || carrito.Cancelado != false || !carrito.CarritoItems!.Any(i => i.Cantidad > 0))
                return BadRequest("El carrito debe estar activo y contener productos.");

            return View("DetallePedido", await CalcularDetalle(carrito));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "CLIENTE")]
        public async Task<IActionResult> CancelarPedido(int id)
        {
            await using var transaction = await _context.IniciarOperacionCompraAsync();
            var pedidos = await PedidosPropios(_context.Pedido!);
            var pedido = await pedidos.Include(p => p.Carrito!).ThenInclude(c => c.CarritoItems!)
                .ThenInclude(i => i.Producto).FirstOrDefaultAsync(p => p.Id == id);
            if (pedido == null)
                return NotFound();
            if (pedido.Estado != 1)
                return BadRequest("Solo se puede cancelar un pedido sin confirmar.");

            // La transición desde 1 y la reposición se guardan juntas para que ocurra una sola vez.
            foreach (var item in pedido.Carrito!.CarritoItems!.Where(i => i.Cantidad > 0))
                item.Producto!.Stock += item.Cantidad;

            pedido.Estado = 6;
            pedido.Carrito.Cancelado = true;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(pedido.FechaCompra < DateTime.Now.AddDays(-90) ? nameof(Pendientes) : nameof(Index));
        } 

        //TO DO METODO CONFIRMAR DE DETALLE PEDIDO

        // GET: Pedidos
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var pedidos = await PedidosVisibles();
            return View(await pedidos.Include(p => p.Carrito!).ThenInclude(c => c.Cliente).OrderByDescending(p => p.Id).ToListAsync());
        }

        // GET: Pedidos/Details/5
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            var pedidos = await PedidosVisibles();
            var pedido = await pedidos.Include(p => p.Carrito!).ThenInclude(c => c.Cliente)
                .Include(p => p.Carrito!).ThenInclude(c => c.CarritoItems!).ThenInclude(i => i.Producto)
                .FirstOrDefaultAsync(p => p.Id == id);
            return pedido == null ? NotFound() : View(pedido);
        }






        // GET: Pedidoes/Edit/5
        [HttpGet]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Edit(int id)
        {
            var pedido = await _context.Pedido!.FirstOrDefaultAsync(p => p.Id == id && p.Estado >= 1 && p.Estado <= 4);
            return pedido == null ? NotFound() : View(pedido);
        }

        // POST: Pedidoes/Edit/5
        // To protect from overposting attacks, enable the specific properties you want to bind to.
        // For more details, see http://go.microsoft.com/fwlink/?LinkId=317598.
        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "EMPLEADO")]
        public async Task<IActionResult> Edit(int id, int estado)
        {
            await using var transaction = await _context.IniciarOperacionCompraAsync();
            var pedido = await _context.Pedido!.FirstOrDefaultAsync(p => p.Id == id && p.Estado >= 1 && p.Estado <= 4);
            if (pedido == null)
                return NotFound();

            if (pedido.Estado < 1 || estado != pedido.Estado + 1 || estado > 5)
                return BadRequest("El pedido debe avanzar al estado siguiente.");

            pedido.Estado = estado;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(pedido.FechaCompra < DateTime.Today ? nameof(Pendientes) : nameof(Index));
        }




        [HttpGet]
        public async Task<IActionResult> Pendientes()
        {
            // Acceso complementario: conserva la cola de hoy y el historial de 90 días.
            var pedidos = _context.Pedido!.AsQueryable();
            if (User.IsInRole("EMPLEADO"))
            {
                var hoy = DateTime.Today;
                pedidos = pedidos.Where(p => p.FechaCompra < hoy && p.Estado >= 1 && p.Estado <= 4);
            }
            else
            {
                pedidos = await PedidosPropios(pedidos.Where(p => p.Estado == 1));
            }

            ViewData["Pendientes"] = true;
            return View(nameof(Index), await pedidos.Include(p => p.Carrito!).ThenInclude(c => c.Cliente).OrderBy(p => p.FechaCompra).ToListAsync());
        }

        [AllowAnonymous, HttpGet]
        public async Task<IActionResult> Seguir(int? numeroPedido)
        {
            if (numeroPedido.HasValue && ModelState.IsValid)
            {
                if (numeroPedido.Value < 30000)
                    ModelState.AddModelError(nameof(numeroPedido), "Ingresá un número de pedido válido.");
                else
                {
                    var estados = await _context.Pedido!.Where(p => p.NroPedido == numeroPedido)
                        .Select(p => p.Estado).Take(2).ToListAsync();
                    if (estados.Count == 1)
                        ViewData["EstadoPedido"] = new Pedido { Estado = estados[0] }.NombreEstado;
                    else
                        ModelState.AddModelError(nameof(numeroPedido), "No se encontró el pedido.");
                }
            }
            return View();
        }

        private static IQueryable<Pedido> PedidosDelDia(IQueryable<Pedido> pedidos)
        {
            var hoy = DateTime.Today;
            var manana = hoy.AddDays(1);
            return pedidos.Where(p => p.FechaCompra >= hoy && p.FechaCompra < manana &&
                p.Estado != 5 && p.Estado != 6);
        }

        private async Task<Carrito?> BuscarCarritoPropio(int id)
        {
            var usuario = await _userManager.GetUserAsync(User);
            if (usuario?.NormalizedEmail == null)
                return null;

            return await _context.Carrito.Include(c => c.Cliente)
                .Include(c => c.CarritoItems!).ThenInclude(i => i.Producto)
                .FirstOrDefaultAsync(c => c.Id == id && c.Cliente!.Email != null &&
                    c.Cliente.Email.ToUpper() == usuario.NormalizedEmail);
        }

        private async Task<IQueryable<Pedido>> PedidosVisibles()
        {
            var pedidos = _context.Pedido!.AsQueryable();
            var desde = DateTime.Now.AddDays(-90);
            return User.IsInRole("EMPLEADO") ? PedidosDelDia(pedidos) :
                await PedidosPropios(pedidos.Where(p => p.FechaCompra >= desde));
        }

        private async Task<IQueryable<Pedido>> PedidosPropios(IQueryable<Pedido> pedidos)
        {
            var usuario = await _userManager.GetUserAsync(User);
            if (usuario?.NormalizedEmail == null)
                return pedidos.Where(p => false);

            return pedidos.Where(p => p.Carrito!.Cliente!.Email != null &&
                p.Carrito.Cliente.Email.ToUpper() == usuario.NormalizedEmail);
        }

        private async Task<DetallePedidoViewModel> CalcularDetalle(Carrito carrito)
        {
            var fechaInicio = DateTime.Now.AddDays(-30);
            var entregados = await _context.Pedido!.CountAsync(p => p.Estado == 5 &&
                p.FechaCompra >= fechaInicio && p.Carrito!.ClienteId == carrito.ClienteId);

            var subtotal = carrito.CarritoItems!.Sum(i => i.PrecioUnitarioConDescuento * i.Cantidad);
            var gastoEnvio = entregados >= 10 ? 0m : 80m;
            return new DetallePedidoViewModel
            {
                CarritoId = carrito.Id,
                Cliente = carrito.Cliente!.Nombre + " " + carrito.Cliente.Apellido,
                Direccion = carrito.Cliente.Direccion,
                Subtotal = subtotal,
                GastoEnvio = gastoEnvio,
                Total = subtotal + gastoEnvio,
                Productos = carrito.CarritoItems!.Where(i => i.Cantidad > 0).ToList()
            };
        }

    }
}
