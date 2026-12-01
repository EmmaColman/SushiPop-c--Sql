using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;
using _20241CYA12B_G3.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

public class DbContext : IdentityDbContext
    {
    public DbContext(DbContextOptions<DbContext> options) : base(options)

    {

    }
        

        public DbSet<_20241CYA12B_G3.Models.Carrito> Carrito { get; set; } = default!;

        public DbSet<_20241CYA12B_G3.Models.CarritoItem>? CarritoItem { get; set; }

        public DbSet<_20241CYA12B_G3.Models.Categoria>? Categoria { get; set; }

        public DbSet<_20241CYA12B_G3.Models.Cliente>? Cliente { get; set; }

        public DbSet<_20241CYA12B_G3.Models.Contacto>? Contacto { get; set; }

        public DbSet<_20241CYA12B_G3.Models.Descuento>? Descuento { get; set; }

        public DbSet<_20241CYA12B_G3.Models.Empleado>? Empleado { get; set; }

        public DbSet<_20241CYA12B_G3.Models.Pedido>? Pedido { get; set; }

        public DbSet<_20241CYA12B_G3.Models.Producto>? Producto { get; set; }

        public DbSet<_20241CYA12B_G3.Models.Reclamo>? Reclamo { get; set; }

        public DbSet<_20241CYA12B_G3.Models.Reserva>? Reserva { get; set; }


            public async Task<IDbContextTransaction> IniciarOperacionCompraAsync()
        {
            var transaccion = await Database.BeginTransactionAsync();
            try
            {
                // Coordina carrito, pedidos y edición de stock en la misma base.
                await Database.ExecuteSqlRawAsync(@"
                    DECLARE @resultado int;
                    EXEC @resultado = sys.sp_getapplock
                        @Resource = N'SushiPop.Compra', @LockMode = 'Exclusive',
                        @LockOwner = 'Transaction', @LockTimeout = 10000;
                    IF @resultado < 0
                        THROW 50010, N'No se pudo iniciar la operación de compra.', 1;
                ");
                return transaccion;
            }
            catch
            {
                await transaccion.DisposeAsync();
                throw;
            }
        }

        public async Task<bool> PuedeComprarAsync(int clienteId)
        {
            var pedidos = Pedido!.Where(p => p.Carrito!.ClienteId == clienteId);
            if (await pedidos.AnyAsync(p => p.Estado == 1))
                return false;

            var hoy = DateTime.Today;
            var manana = hoy.AddDays(1);
            var cantidad = await pedidos.CountAsync(p => p.FechaCompra >= hoy && p.FechaCompra < manana);
            return cantidad < 3;
        }
}
