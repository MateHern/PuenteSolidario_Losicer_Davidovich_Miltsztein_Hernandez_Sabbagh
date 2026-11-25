using Microsoft.AspNetCore.Mvc;
using ProgramacionXEfsi_Puente.Models;

namespace ProgramacionXEfsi_Puente.Controllers
{
    public class OngController : Controller
    {
        private readonly ILogger<OngController> _logger;

        public OngController(ILogger<OngController> logger)
        {
            _logger = logger;
        }

        [RequireRole("Ong")]
        public IActionResult Dashboard()
        {
            var ongId = HttpContext.Session.GetInt32("OngId");
            var publicaciones = ongId.HasValue ? BD.ObtenerPublicacionesPorOrganizacion(ongId.Value) : new List<Publicacion>();

            if (ongId.HasValue)
            {
                var organizacion = BD.ObtenerOrganizacionPorId(ongId.Value);
                if (organizacion != null)
                {
                    var partesUbicacion = new[] { organizacion.Direccion, organizacion.Barrio }
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .Select(x => x.Trim())
                        .Distinct(StringComparer.OrdinalIgnoreCase);

                    ViewBag.UbicacionOrganizacion = string.Join(", ", partesUbicacion);
                    ViewBag.NecesidadesPermitidas = BD.ObtenerCategoriasNecesidad();
                }
            }

            ViewBag.OngNombre = HttpContext.Session.GetString("OngNombre") ?? "ONG";
            return View(publicaciones);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Ong")]
        public IActionResult CrearPublicacion(string nombreDelPedido, string tipoDePropuesta, string descripcion, string[] necesidades, Dictionary<string, int>? cantidades, string? cosasQueNecesitan, DateTime? fechaLimite, IFormFile? imagen)
        {
            var ongId = HttpContext.Session.GetInt32("OngId");

            if (!ongId.HasValue)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            if (string.IsNullOrWhiteSpace(nombreDelPedido) || string.IsNullOrWhiteSpace(tipoDePropuesta) || string.IsNullOrWhiteSpace(descripcion))
            {
                TempData["ErrorPublicacion"] = "Completá nombre, tipo y descripción de la publicación.";
                return RedirectToAction("Dashboard");
            }

            if (fechaLimite.HasValue && fechaLimite.Value.Date <= DateTime.Today)
            {
                TempData["ErrorPublicacion"] = "La fecha límite debe ser posterior al día de hoy.";
                return RedirectToAction("Dashboard");
            }

            string? imagenUrl = null;
            if (imagen != null && imagen.Length > 0)
            {
                var extension = Path.GetExtension(imagen.FileName);
                var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };

                if (!extensionesPermitidas.Contains(extension, StringComparer.OrdinalIgnoreCase))
                {
                    TempData["ErrorPublicacion"] = "La imagen debe ser JPG, JPEG, PNG o WEBP.";
                    return RedirectToAction("Dashboard");
                }

                var carpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "publicaciones");
                Directory.CreateDirectory(carpeta);

                var nombreArchivo = $"{Guid.NewGuid():N}{extension}";
                var rutaCompleta = Path.Combine(carpeta, nombreArchivo);

                using (var stream = new FileStream(rutaCompleta, FileMode.Create))
                {
                    imagen.CopyTo(stream);
                }

                imagenUrl = $"/uploads/publicaciones/{nombreArchivo}";
            }

            var necesidadesTexto = necesidades != null && necesidades.Length > 0
                ? string.Join(", ", necesidades.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()))
                : string.Empty;

            var necesidadesCantidad = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            if (necesidades != null)
            {
                foreach (var necesidad in necesidades.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct(StringComparer.OrdinalIgnoreCase))
                {
                    if (cantidades != null && cantidades.TryGetValue(necesidad, out var cantidad) && cantidad > 0)
                    {
                        necesidadesCantidad[necesidad] = cantidad;
                    }
                }
            }

            if (necesidades != null && necesidades.Length > 0 && necesidadesCantidad.Count == 0)
            {
                TempData["ErrorPublicacion"] = "Indicá una cantidad mayor a cero para cada necesidad seleccionada.";
                return RedirectToAction("Dashboard");
            }

            try
            {
                var publicacionId = BD.RegistrarPublicacion(ongId.Value, nombreDelPedido.Trim(), tipoDePropuesta.Trim(), descripcion.Trim(), necesidadesTexto, cosasQueNecesitan?.Trim() ?? string.Empty, fechaLimite, imagenUrl);
                if (publicacionId <= 0)
                {
                    TempData["ErrorPublicacion"] = "No se pudo crear la publicación. Revisá los datos e intentá nuevamente.";
                    return RedirectToAction("Dashboard");
                }

                if (necesidadesCantidad.Count > 0)
                {
                    try
                    {
                        BD.RegistrarNecesidadesPublicacion(publicacionId, necesidadesCantidad);
                        BD.RegistrarNecesidadesOrganizacion(ongId.Value, necesidadesCantidad.Keys);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            "La publicación {PublicacionId} se creó, pero no se pudieron registrar sus cantidades.",
                            publicacionId);
                        TempData["OkPublicacion"] = "La publicación fue creada. Las cantidades detalladas se podrán revisar nuevamente.";
                    }
                }

                TempData["OkPublicacion"] = "Publicación creada correctamente.";
                return RedirectToAction("Index", "Catalogo");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear una publicación para la ONG {OngId}: {Mensaje}", ongId.Value, ex.Message);
                TempData["ErrorPublicacion"] = $"No se pudo crear la publicación: {ex.Message}";
                return RedirectToAction("Dashboard");
            }
        }

        [RequireRole("Ong")]
        public IActionResult Perfil()
        {
            var ongId = HttpContext.Session.GetInt32("OngId");

            if (!ongId.HasValue)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            var organizacion = BD.ObtenerOrganizacionPorId(ongId.Value);
            if (organizacion == null)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            var nombreSesion = HttpContext.Session.GetString("OngNombre");
            var emailSesion = HttpContext.Session.GetString("OngEmail");
            var telefonoSesion = HttpContext.Session.GetString("OngTelefono");
            var direccionSesion = HttpContext.Session.GetString("OngDireccion");
            var barrioSesion = HttpContext.Session.GetString("OngBarrio");
            var descripcionSesion = HttpContext.Session.GetString("OngDescripcion");
            var necesidadesSesion = HttpContext.Session.GetString("OngNecesidades");

            organizacion.Nombre = !string.IsNullOrWhiteSpace(nombreSesion) ? nombreSesion : organizacion.Nombre;
            organizacion.Email = !string.IsNullOrWhiteSpace(emailSesion) ? emailSesion : organizacion.Email;
            organizacion.Telefono = !string.IsNullOrWhiteSpace(telefonoSesion) ? telefonoSesion : organizacion.Telefono;
            organizacion.Direccion = !string.IsNullOrWhiteSpace(direccionSesion) ? direccionSesion : organizacion.Direccion;
            organizacion.Barrio = !string.IsNullOrWhiteSpace(barrioSesion) ? barrioSesion : organizacion.Barrio;
            organizacion.Descripcion = !string.IsNullOrWhiteSpace(descripcionSesion) ? descripcionSesion : organizacion.Descripcion;
            organizacion.Necesidades = !string.IsNullOrWhiteSpace(necesidadesSesion) ? necesidadesSesion : organizacion.Necesidades;

            var donaciones = BD.ObtenerDonacionesRecibidasPorOrganizacion(ongId.Value);
            ViewBag.DonacionesRecibidas = donaciones;

            return View(organizacion);
        }

        [HttpGet]
        [RequireRole("Ong")]
        public IActionResult Editar()
        {
            var ongId = HttpContext.Session.GetInt32("OngId");
            if (!ongId.HasValue)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            var organizacion = BD.ObtenerOrganizacionPorId(ongId.Value);
            if (organizacion == null)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            ViewBag.Provincias = BD.ObtenerProvinciasConId();

            return View(new EditarOrganizacionInput
            {
                Id = organizacion.Id,
                Nombre = organizacion.Nombre,
                Email = organizacion.Email,
                Telefono = organizacion.Telefono,
                Descripcion = organizacion.Descripcion,
                Calle = organizacion.Calle,
                Numero = organizacion.Numero,
                Localidad = organizacion.Localidad,
                CodigoPostal = organizacion.CodigoPostal,
                IdProvincia = organizacion.IdProvincia,
                FotoPerfil = organizacion.FotoPerfil
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [RequireRole("Ong")]
        public async Task<IActionResult> Editar(EditarOrganizacionInput model, IFormFile? foto)
        {
            var ongId = HttpContext.Session.GetInt32("OngId");
            if (!ongId.HasValue)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            model.Id = ongId.Value;
            var organizacionActual = BD.ObtenerOrganizacionPorId(ongId.Value);
            if (organizacionActual == null)
            {
                return RedirectToAction("Login", "Cuenta");
            }

            model.Nombre = model.Nombre?.Trim() ?? string.Empty;
            model.Email = model.Email?.Trim() ?? string.Empty;
            model.Telefono = model.Telefono?.Trim() ?? string.Empty;
            model.Descripcion = model.Descripcion?.Trim() ?? string.Empty;
            model.Calle = model.Calle?.Trim() ?? string.Empty;
            model.Localidad = model.Localidad?.Trim() ?? string.Empty;

            if (model.Numero < 0)
                ModelState.AddModelError(nameof(model.Numero), "El número no puede ser negativo.");
            if (model.CodigoPostal < 0)
                ModelState.AddModelError(nameof(model.CodigoPostal), "El código postal no puede ser negativo.");

            if (string.IsNullOrWhiteSpace(model.Nombre))
                model.Nombre = organizacionActual.Nombre;
            if (string.IsNullOrWhiteSpace(model.Email))
                model.Email = organizacionActual.Email;
            if (string.IsNullOrWhiteSpace(model.Telefono))
                model.Telefono = organizacionActual.Telefono;
            if (string.IsNullOrWhiteSpace(model.Descripcion))
                model.Descripcion = organizacionActual.Descripcion;
            if (string.IsNullOrWhiteSpace(model.Calle))
                model.Calle = organizacionActual.Calle;
            if (model.Numero == 0)
                model.Numero = organizacionActual.Numero;
            if (string.IsNullOrWhiteSpace(model.Localidad))
                model.Localidad = organizacionActual.Localidad;
            if (model.CodigoPostal == 0)
                model.CodigoPostal = organizacionActual.CodigoPostal;
            if (model.IdProvincia <= 0)
                model.IdProvincia = organizacionActual.IdProvincia;

            if (!string.IsNullOrEmpty(model.NuevaClave) || !string.IsNullOrEmpty(model.ConfirmarClave))
            {
                if (model.NuevaClave != model.ConfirmarClave)
                    ModelState.AddModelError(nameof(model.ConfirmarClave), "Las contraseñas no coinciden.");
                else if (model.NuevaClave!.Length < 4)
                    ModelState.AddModelError(nameof(model.NuevaClave), "La contraseña debe tener al menos 4 caracteres.");
            }

            if (foto != null && foto.Length > 0)
            {
                var extension = Path.GetExtension(foto.FileName).ToLowerInvariant();
                if (!new[] { ".jpg", ".jpeg", ".png", ".webp" }.Contains(extension))
                    ModelState.AddModelError(string.Empty, "La foto debe ser JPG, JPEG, PNG o WEBP.");
                else if (foto.Length > 5 * 1024 * 1024)
                    ModelState.AddModelError(string.Empty, "La foto no puede superar los 5 MB.");
            }

            if (!ModelState.IsValid)
            {
                model.FotoPerfil = organizacionActual.FotoPerfil;
                ViewBag.Provincias = BD.ObtenerProvinciasConId();
                return View(model);
            }

            var fotoPerfil = organizacionActual.FotoPerfil;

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

                var actualizado = BD.ActualizarPerfilOrganizacion(
                    ongId.Value,
                    model.Nombre,
                    model.Email,
                    model.Telefono,
                    model.Descripcion,
                    model.Calle,
                    model.Numero,
                    model.Localidad,
                    model.CodigoPostal,
                    model.IdProvincia,
                    model.NuevaClave,
                    fotoPerfil);

                if (!actualizado)
                {
                    ModelState.AddModelError(string.Empty, "No se pudo actualizar el perfil. El correo electrónico ya está registrado por otra cuenta.");
                    model.FotoPerfil = fotoPerfil;
                    ViewBag.Provincias = BD.ObtenerProvinciasConId();
                    return View(model);
                }

                HttpContext.Session.SetString("OngNombre", model.Nombre);
                HttpContext.Session.SetString("OngEmail", model.Email);
                HttpContext.Session.SetString("OngTelefono", model.Telefono);
                HttpContext.Session.SetString("OngDireccion", $"{model.Calle} {model.Numero}".Trim());
                HttpContext.Session.SetString("OngBarrio", model.Localidad);
                HttpContext.Session.SetString("OngDescripcion", model.Descripcion);
                HttpContext.Session.SetString("OngFotoPerfil", fotoPerfil);

                TempData["OkPerfil"] = "Perfil actualizado correctamente.";
                return RedirectToAction("Perfil");
            }
            catch (IOException ex)
            {
                _logger.LogError(ex, "Error al guardar la foto de perfil de la ONG {OngId}", ongId.Value);
                ModelState.AddModelError(string.Empty, $"No se pudo guardar la foto de perfil: {ex.Message}");
            }
            catch (UnauthorizedAccessException ex)
            {
                _logger.LogError(ex, "Sin permisos para guardar la foto de la ONG {OngId}", ongId.Value);
                ModelState.AddModelError(string.Empty, $"Sin permisos para guardar la foto de perfil: {ex.Message}");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al actualizar el perfil de la ONG {OngId}", ongId.Value);
                ModelState.AddModelError(string.Empty, "No se pudo actualizar el perfil. Intentá nuevamente.");
            }

            model.FotoPerfil = fotoPerfil;
            ViewBag.Provincias = BD.ObtenerProvinciasConId();
            return View(model);
        }
    }
}
