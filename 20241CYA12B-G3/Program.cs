using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Identity;
var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<DbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DbContext") ?? throw new InvalidOperationException("Connection string 'DbContext' not found.")));


builder.Services.AddIdentity<IdentityUser, IdentityRole>(options => options.User.RequireUniqueEmail = true)
    .AddDefaultTokenProviders()
    .AddEntityFrameworkStores<DbContext>();
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Identity/Account/Login";
    options.AccessDeniedPath = "/Identity/Account/AccessDenied";
});

// Add services to the container.
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages().AddRazorRuntimeCompilation();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();
app.UseAuthentication();

app.UseAuthorization();
app.Use(async (http, next) =>
{
    // La ficha usa el correo como vínculo y el esquema no admite reasignar ese vínculo.
    // Las páginas que requieren IEmailSender están deshabilitadas porque no hay servicio de correo.
    if (http.GetRouteValue("page") is string pagina &&
        (pagina == "/Account/Manage/Email" || pagina == "/Account/ConfirmEmailChange" ||
         pagina == "/Account/Manage/DeletePersonalData" ||
         pagina == "/Account/ForgotPassword" || pagina == "/Account/ResendEmailConfirmation" ||
         pagina == "/Account/RegisterConfirmation" || pagina == "/Account/ExternalLogin"))
    {
        http.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }

    var usuario = http.User;
    var esCliente = usuario.IsInRole("CLIENTE");
    var esEmpleado = usuario.IsInRole("EMPLEADO");
    if ((!esCliente && !esEmpleado) || usuario.IsInRole("ADMIN"))
    {
        await next();
        return;
    }

    var pendiente = esCliente ? "/Clientes/Create" : "/Empleados/CompletarFicha";
    var ruta = http.Request.Path.Value?.TrimEnd('/');
    if (string.Equals(ruta, pendiente, StringComparison.OrdinalIgnoreCase) ||
        string.Equals(ruta, "/Identity/Account/Logout", StringComparison.OrdinalIgnoreCase))
    {
        await next();
        return;
    }

    var gestor = http.RequestServices.GetRequiredService<UserManager<IdentityUser>>();
    var correo = (await gestor.GetUserAsync(usuario))?.NormalizedEmail;
    var db = http.RequestServices.GetRequiredService<DbContext>();
    var tieneFicha = correo != null && (esCliente
        ? await db.Cliente!.AnyAsync(c => c.Email != null && c.Email.ToUpper() == correo)
        : await db.Empleado!.AnyAsync(e => e.Email != null && e.Email.ToUpper() == correo));
    if (!tieneFicha)
    {
        http.Response.Redirect(http.Request.PathBase + pendiente);
        return;
    }

    await next();
});
app.MapRazorPages();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
