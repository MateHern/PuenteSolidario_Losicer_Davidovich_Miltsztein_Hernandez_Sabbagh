using System.Data.SqlClient;
using Microsoft.AspNetCore.Mvc;
using ProgramacionXEfsi_Puente.Models;

namespace ProgramacionXEfsi_Puente.Controllers
{
    public class UsuarioController : Controller
    {
        private readonly ILogger<UsuarioController> _logger;

        public UsuarioController(ILogger<UsuarioController> logger)
        {
            _logger = logger;
        }

        [RequireRole("Usuario")]
        public IActionResult Perfil()
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (!usuarioId.HasValue)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            var usuario = BD.ObtenerUsuarioPorId(usuarioId.Value);

            if (usuario == null)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            var nombreSesion = HttpContext.Session.GetString("UsuarioNombre");
            var apellidoSesion = HttpContext.Session.GetString("UsuarioApellido");
            var nombreUsuarioSesion = HttpContext.Session.GetString("UsuarioNombreUsuario");
            var emailSesion = HttpContext.Session.GetString("UsuarioEmail");
            var telefonoSesion = HttpContext.Session.GetString("UsuarioTelefono");
            var redSocialSesion = HttpContext.Session.GetString("UsuarioRedSocial");

            usuario.Nombre = !string.IsNullOrWhiteSpace(nombreSesion) ? nombreSesion : usuario.Nombre;
            usuario.Apellido = !string.IsNullOrWhiteSpace(apellidoSesion) ? apellidoSesion : usuario.Apellido;
            usuario.NombreUsuario = !string.IsNullOrWhiteSpace(nombreUsuarioSesion) ? nombreUsuarioSesion : usuario.NombreUsuario;
            usuario.Email = !string.IsNullOrWhiteSpace(emailSesion) ? emailSesion : usuario.Email;
            usuario.Telefono = !string.IsNullOrWhiteSpace(telefonoSesion) ? telefonoSesion : usuario.Telefono;
            usuario.RedSocial = !string.IsNullOrWhiteSpace(redSocialSesion) ? redSocialSesion : usuario.RedSocial;

            return View(usuario);
        }

        [HttpGet]
        [RequireRole("Usuario")]
        public IActionResult Editar()
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            if (!usuarioId.HasValue)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            var usuario = BD.ObtenerUsuarioPorId(usuarioId.Value);
            if (usuario == null)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            return View(new EditarPerfilInput
            {
                Id = usuario.Id,
                NombreUsuario = usuario.NombreUsuario,
                Email = usuario.Email,
                Telefono = usuario.Telefono,
                FotoPerfil = usuario.FotoPerfil
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Usuario")]
        public async Task<IActionResult> Editar(EditarPerfilInput model, IFormFile? foto)
        {
            var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
            if (!usuarioId.HasValue)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            model.Id = usuarioId.Value;
            var usuarioActual = BD.ObtenerUsuarioPorId(usuarioId.Value);

            model.NombreUsuario = model.NombreUsuario?.Trim() ?? string.Empty;
            model.Email = model.Email?.Trim() ?? string.Empty;
            model.Telefono = model.Telefono?.Trim() ?? string.Empty;

            if (usuarioActual == null)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            if (string.IsNullOrWhiteSpace(model.NombreUsuario))
            {
                model.NombreUsuario = usuarioActual.NombreUsuario;
            }

            if (string.IsNullOrWhiteSpace(model.Email))
            {
                model.Email = usuarioActual.Email;
            }

            if (string.IsNullOrWhiteSpace(model.Telefono))
            {
                model.Telefono = usuarioActual.Telefono;
            }

            if (!string.IsNullOrEmpty(model.NuevaClave) || !string.IsNullOrEmpty(model.ConfirmarClave))
            {
                if (model.NuevaClave != model.ConfirmarClave)
                {
                    ModelState.AddModelError("ConfirmarClave", "Las contraseñas no coinciden.");
                }
                else if (model.NuevaClave!.Length < 4)
                {
                    ModelState.AddModelError("NuevaClave", "La contraseña debe tener al menos 4 caracteres.");
                }
            }

            if (foto != null && foto.Length > 0)
            {
                var extension = Path.GetExtension(foto.FileName).ToLowerInvariant();
                if (!new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(extension))
                {
                    ModelState.AddModelError(string.Empty, "La foto debe ser JPG, JPEG, PNG o WEBP.");
                }
                else if (foto.Length > 5 * 1024 * 1024)
                {
                    ModelState.AddModelError(string.Empty, "La foto no puede superar los 5 MB.");
                }
            }

            if (!ModelState.IsValid)
            {
                model.FotoPerfil = usuarioActual.FotoPerfil;
                return View(model);
            }

            var fotoPerfil = usuarioActual.FotoPerfil;

            try
            {
                if (foto != null && foto.Length > 0)
                {
                    var carpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "perfiles");
                    Directory.CreateDirectory(carpeta);
                    var extension = Path.GetExtension(foto.FileName).ToLowerInvariant();
                    var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
                    var rutaCompleta = Path.Combine(carpeta, nombreArchivo);

                    using var stream = new FileStream(rutaCompleta, FileMode.Create);
                    await foto.CopyToAsync(stream);
                    fotoPerfil = $"/uploads/perfiles/{nombreArchivo}";
                }

                if (BD.ActualizarPerfilUsuario(usuarioId.Value, model.NombreUsuario, model.Email,
                    model.Telefono, model.NuevaClave, fotoPerfil))
                {
                    HttpContext.Session.SetString("UsuarioNombre", usuarioActual?.Nombre ?? "Usuario");
                    HttpContext.Session.SetString("UsuarioNombreUsuario", model.NombreUsuario);
                    HttpContext.Session.SetString("UsuarioEmail", model.Email);
                    HttpContext.Session.SetString("UsuarioTelefono", model.Telefono);
                    HttpContext.Session.SetString("UsuarioFotoPerfil", fotoPerfil);
                    TempData["OkPerfil"] = "Perfil actualizado correctamente.";
                    return RedirectToAction("Perfil");
                }

                ModelState.AddModelError(string.Empty,
                    "No se pudo actualizar el perfil: el correo electrónico o el nombre de usuario ya están registrados por otra cuenta.");
            }
            catch (SqlException ex)
            {
                _logger.LogError(ex,
                    "Error SQL al actualizar el perfil del usuario {UsuarioId}. SQL {SqlNumber}: {SqlMessage}",
                    usuarioId.Value, ex.Number, ex.Message);

                ModelState.AddModelError(string.Empty,
                    $"Error de base de datos al actualizar el perfil (SQL {ex.Number}): {ex.Message}");
            }
            catch (IOException ex)
            {
                _logger.LogError(ex,
                    "Error al guardar la foto del perfil del usuario {UsuarioId}: {Mensaje}",
                    usuarioId.Value, ex.Message);

                ModelState.AddModelError(string.Empty,
                    $"No se pudo guardar la foto de perfil: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex,
                    "Sin permisos para guardar la foto del usuario {UsuarioId}: {Mensaje}",
                    usuarioId.Value, ex.Message);

                ModelState.AddModelError(string.Empty,
                    $"Sin permisos para guardar la foto de perfil: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex,
                    "Error inesperado al actualizar el perfil del usuario {UsuarioId}: {Tipo}: {Mensaje}",
                    usuarioId.Value, ex.GetType().Name, ex.Message);

                ModelState.AddModelError(string.Empty,
                    $"Error inesperado ({ex.GetType().Name}): {ex.Message}");
            }

            model.FotoPerfil = fotoPerfil;
            return View(model);
        }
    }
}
