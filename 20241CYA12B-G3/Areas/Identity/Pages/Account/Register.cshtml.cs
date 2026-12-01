// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
#nullable disable

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.UI.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace _20241CYA12B_G3.Areas.Identity.Pages.Account
{
    public class RegisterModel : PageModel
    {
        private readonly SignInManager<IdentityUser> _signInManager;
        private readonly UserManager<IdentityUser> _userManager;
        private readonly IUserStore<IdentityUser> _userStore;
        private readonly IUserEmailStore<IdentityUser> _emailStore;
        private readonly ILogger<RegisterModel> _logger;
        //private readonly IEmailSender _emailSender;
        private readonly DbContext _context;
        private readonly IConfiguration _configuration;
        private readonly RoleManager<IdentityRole> _roleManager; 

        public RegisterModel(
            UserManager<IdentityUser> userManager,
            IUserStore<IdentityUser> userStore,
            SignInManager<IdentityUser> signInManager,
            ILogger<RegisterModel> logger,
            //IEmailSender emailSender)
            RoleManager<IdentityRole> roleManager,
            DbContext context,
            IConfiguration configuration
            )
        {
            _userManager = userManager;
            _userStore = userStore;
            _emailStore = GetEmailStore();
            _signInManager = signInManager;
            _logger = logger;
            //_emailSender = emailSender;
            _roleManager = roleManager;
            _context = context;
            _configuration = configuration;

    }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        [BindProperty]
        public InputModel Input { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public string ReturnUrl { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public IList<AuthenticationScheme> ExternalLogins { get; set; }

        /// <summary>
        ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
        ///     directly from your code. This API may change or be removed in future releases.
        /// </summary>
        public class InputModel
        {
            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required(ErrorMessage = "Completá este campo.")]
            [EmailAddress(ErrorMessage = "Ingresá un correo electrónico válido.")]
            [Display(Name = "Correo electrónico")]
            public string Email { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [Required(ErrorMessage = "Completá este campo.")]
            [StringLength(100, ErrorMessage = "La contraseña debe tener entre {2} y {1} caracteres.", MinimumLength = 6)]
            [DataType(DataType.Password)]
            [Display(Name = "Contraseña")]
            public string Password { get; set; }

            /// <summary>
            ///     This API supports the ASP.NET Core Identity default UI infrastructure and is not intended to be used
            ///     directly from your code. This API may change or be removed in future releases.
            /// </summary>
            [DataType(DataType.Password)]
            [Display(Name = "Repetir contraseña")]
            [Compare("Password", ErrorMessage = "Las contraseñas deben coincidir.")]
            public string ConfirmPassword { get; set; }
        }


        public async Task OnGetAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
        }

        public async Task<IActionResult> OnPostAsync(string returnUrl = null)
        {
            ReturnUrl = returnUrl;
            ExternalLogins = (await _signInManager.GetExternalAuthenticationSchemesAsync()).ToList();
            if (!ModelState.IsValid)
                return Page();

            await using var transaction = await _context.Database.BeginTransactionAsync();
            var resultado = await InicializarRoles();
            if (!resultado.Succeeded)
                return MostrarErrores(resultado);

            var user = CreateUser();
            await _userStore.SetUserNameAsync(user, Input.Email, CancellationToken.None);
            await _emailStore.SetEmailAsync(user, Input.Email, CancellationToken.None);

            resultado = await _userManager.CreateAsync(user, Input.Password);
            if (!resultado.Succeeded)
                return MostrarErrores(resultado);

            resultado = await _userManager.AddToRoleAsync(user, "CLIENTE");
            if (!resultado.Succeeded)
                return MostrarErrores(resultado);

            await transaction.CommitAsync();
            await _signInManager.SignInAsync(user, isPersistent: false);
            return RedirectToAction("Create", "Clientes", new { area = "" });
        }

        private IActionResult MostrarErrores(IdentityResult resultado)
        {
            foreach (var error in resultado.Errors)
                ModelState.AddModelError(string.Empty, error.Description);

            return Page();
        }

        private async Task<IdentityResult> InicializarRoles()
        {
            // El inicializador original se ejecuta desde el POST, con la validación de Razor Pages.
            const string correoAdministrador = "admin@ort.edu.ar";
            var administradorExistente = await _userManager.FindByNameAsync(correoAdministrador);
            var claveInicial = administradorExistente == null ? _configuration["BootstrapAdmin:Password"] : null;
            if (administradorExistente == null && string.IsNullOrWhiteSpace(claveInicial))
            {
                return IdentityResult.Failed(new IdentityError
                {
                    Code = "BootstrapAdminPasswordMissing",
                    Description = "Falta configurar la contraseña inicial del administrador. Contactá a quien administra la aplicación."
                });
            }

            foreach (var rol in new[] { "ADMIN", "EMPLEADO", "CLIENTE" })
            {
                if (await _roleManager.RoleExistsAsync(rol))
                    continue;

                var resultado = await _roleManager.CreateAsync(new IdentityRole(rol));
                if (!resultado.Succeeded)
                    return resultado;
            }

            if (administradorExistente != null)
                return IdentityResult.Success;

            var administrador = CreateUser();
            await _userStore.SetUserNameAsync(administrador, correoAdministrador, CancellationToken.None);
            await _emailStore.SetEmailAsync(administrador, correoAdministrador, CancellationToken.None);
            var creacion = await _userManager.CreateAsync(administrador, claveInicial);
            return creacion.Succeeded ? await _userManager.AddToRoleAsync(administrador, "ADMIN") : creacion;
        }
        private IdentityUser CreateUser()
        {
            try
            {
                return Activator.CreateInstance<IdentityUser>();
            }
            catch
            {
                throw new InvalidOperationException($"Can't create an instance of '{nameof(IdentityUser)}'. " +
                    $"Ensure that '{nameof(IdentityUser)}' is not an abstract class and has a parameterless constructor, or alternatively " +
                    $"override the register page in /Areas/Identity/Pages/Account/Register.cshtml");
            }
        }

        private IUserEmailStore<IdentityUser> GetEmailStore()
        {
            if (!_userManager.SupportsUserEmail)
            {
                throw new NotSupportedException("The default UI requires a user store with email support.");
            }
            return (IUserEmailStore<IdentityUser>)_userStore;
        }
    }
}
