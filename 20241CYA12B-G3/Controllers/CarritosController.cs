using _20241CYA12B_G3.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using System.Collections;
using System.Collections.Generic;


namespace _20241CYA12B_G3.Controllers
{
    [Authorize(Roles = "CLIENTE")]
    public class CarritosController : Controller
    {
        private readonly DbContext _context;
        private readonly UserManager<IdentityUser> _userManager;

        public CarritosController(DbContext context, UserManager<IdentityUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: Carritos
        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var cliente = await BuscarCliente();
            if (cliente == null)
                return RedirectToAction("Create", "Clientes");

            var carrito = await CarritosActivos(cliente.Id).FirstOrDefaultAsync();
            return View(carrito);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> AgregarEditarProducto(int productoId)
        {
            await using var transaction = await _context.IniciarOperacionCompraAsync();
            var cliente = await BuscarCliente();
            if (cliente == null)
                return RedirectToAction("Create", "Clientes");

            var producto = await _context.Producto!.FindAsync(productoId);
            if (producto == null)
                return NotFound();

            var disponible = await _context.PuedeComprarAsync(cliente.Id);
            if (!disponible)
                return ErrorCarrito("Tenés un pedido pendiente o alcanzaste el límite diario.");
            if (producto.Stock < 1)
                return ErrorCarrito("No hay stock disponible para ese producto.");

            var carrito = await CarritosActivos(cliente.Id).FirstOrDefaultAsync();
            if (carrito == null)
            {
                carrito = new Carrito
                {
                    ClienteId = cliente.Id,
                    Procesado = false,
                    Cancelado = false,
                    CarritoItems = new List<CarritoItem>()
                };
                _context.Carrito.Add(carrito);
            }

            var item = carrito.CarritoItems!.FirstOrDefault(i => i.ProductoId == productoId && i.Cantidad > 0);
            if (item == null)
            {
                var dia = Descuento.DiaDeSemana(DateTime.Today);
                var descuento = await _context.Descuento!
                    .Where(d => d.Activo && d.Dia == dia && d.ProductoId == productoId)
                    .OrderBy(d => d.Id)
                    .FirstOrDefaultAsync();

                // Criterio complementario: tope por unidad y precio fijado al reservar.
                // Redondear el precio final a dos decimales, con los empates alejados de cero.
                var rebaja = descuento == null ? 0m :
                    Math.Min(producto.Precio * descuento.Porcentaje / 100m, descuento.DescuentoMaximo);
                carrito.CarritoItems.Add(new CarritoItem
                {
                    Cantidad = 1,
                    ProductoId = productoId,
                    PrecioUnitarioConDescuento = decimal.Round(producto.Precio - rebaja, 2, MidpointRounding.AwayFromZero)
                });
            }
            else
            {
                item.Cantidad++;
            }

            producto.Stock--;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }
















        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> VaciarCarrito(int id)
        {
            await using var transaction = await _context.IniciarOperacionCompraAsync();
            var cliente = await BuscarCliente();
            if (cliente == null)
                return RedirectToAction("Create", "Clientes");

            var carrito = await CarritosActivos(cliente.Id).FirstOrDefaultAsync(c => c.Id == id);
            if (carrito == null)
                return NotFound();

            foreach (var item in carrito.CarritoItems!)
                item.Producto!.Stock += item.Cantidad;

            // Los ítems se conservan como historial de la cancelación.
            carrito.Cancelado = true;
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarCantidad(int id, [Microsoft.AspNetCore.Mvc.ModelBinding.BindRequired] int cantidad)
        {
            if (!ModelState.IsValid || cantidad < 0)
                return ErrorCarrito("Ingresá una cantidad válida.");

            await using var transaction = await _context.IniciarOperacionCompraAsync();
            var cliente = await BuscarCliente();
            if (cliente == null)
                return RedirectToAction("Create", "Clientes");

            var item = await _context.CarritoItem!.Include(i => i.Producto).FirstOrDefaultAsync(i =>
                i.Id == id && i.Cantidad > 0 && i.Carrito!.ClienteId == cliente.Id &&
                i.Carrito.Procesado == false && i.Carrito.Cancelado == false);
            if (item == null)
                return NotFound();

            var diferencia = cantidad - item.Cantidad;
            if (diferencia > item.Producto!.Stock && diferencia > 0)
                return ErrorCarrito("No hay stock suficiente para esa cantidad.");

            if (diferencia > 0 && !await _context.PuedeComprarAsync(cliente.Id))
                return ErrorCarrito("Tenés un pedido pendiente o alcanzaste el límite diario.");

            item.Producto.Stock -= diferencia;
            // La cantidad cero quita la línea de la vista sin borrar su registro.
            item.Cantidad = cantidad;

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();
            return RedirectToAction(nameof(Index));
        }

        private IQueryable<Carrito> CarritosActivos(int clienteId) =>
            _context.Carrito.Include(c => c.CarritoItems!).ThenInclude(i => i.Producto)
                .Where(c => c.ClienteId == clienteId && c.Procesado == false && c.Cancelado == false)
                .OrderBy(c => c.Id);

        private async Task<Cliente?> BuscarCliente()
        {
            var usuario = await _userManager.GetUserAsync(User);
            return usuario?.NormalizedEmail == null ? null : await _context.Cliente!
                .FirstOrDefaultAsync(c => c.Email != null && c.Email.ToUpper() == usuario.NormalizedEmail);
        }

        private IActionResult ErrorCarrito(string mensaje)
        {
            TempData["ErrorCarrito"] = mensaje;
            return RedirectToAction(nameof(Index));
        }

    }
}
