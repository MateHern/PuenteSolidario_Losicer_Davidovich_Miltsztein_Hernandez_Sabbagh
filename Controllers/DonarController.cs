using Microsoft.AspNetCore.Mvc;
using ProgramacionXEfsi_Puente.Models;

namespace ProgramacionXEfsi_Puente.Controllers;

public class DonarController : Controller
{
    [RequireRole("Usuario")]
    public IActionResult Index(int? idOrganizacion, int? idPublicacion)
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

        Publicacion? publicacion = null;
        Organizacion? organizacionSeleccionada = null;

        if (idPublicacion.HasValue)
        {
            publicacion = BD.ObtenerPublicacionPorId(idPublicacion.Value);
            if (publicacion != null)
            {
                if (publicacion.PorcentajeGeneral >= 100)
                {
                    TempData["DonacionError"] = "Esta publicación ya alcanzó su meta y no admite nuevas donaciones.";
                    return RedirectToAction("Index", "Catalogo");
                }

                organizacionSeleccionada = BD.ObtenerOrganizacionPorId(publicacion.IdOrganizacion);
            }
        }

        if (organizacionSeleccionada == null && idOrganizacion.HasValue)
        {
            organizacionSeleccionada = BD.ObtenerOrganizacionPorId(idOrganizacion.Value);
        }

        organizacionSeleccionada ??= BD.ObtenerOrganizaciones().FirstOrDefault();

        if (organizacionSeleccionada == null)
        {
            TempData["DonacionError"] = "No hay organizaciones disponibles para recibir la donación.";
            return RedirectToAction("Index", "Catalogo");
        }

        ViewBag.UsuarioNombre = usuario.Nombre;
        ViewBag.UsuarioApellido = usuario.Apellido;
        ViewBag.UsuarioEmail = usuario.Email;
        ViewBag.OrganizacionSeleccionada = organizacionSeleccionada;
        ViewBag.OrganizacionId = organizacionSeleccionada.Id;
        ViewBag.Publicacion = publicacion;
        ViewBag.IdPublicacion = idPublicacion ?? publicacion?.Id ?? 0;

        var necesidadesOrganizacion = BD.ObtenerNecesidadesOrganizacion(organizacionSeleccionada.Id);
        ViewBag.NecesidadesOrganizacion = necesidadesOrganizacion;

        if (publicacion != null)
        {
            var necesidadesDisponibles = publicacion.NecesidadesDetalle
                .Where(x => x.Restante > 0)
                .ToList();

            if (necesidadesDisponibles.Count == 0)
            {
                necesidadesDisponibles = BD.ObtenerNecesidadesLegacyPublicacion(publicacion, null)
                    .Where(x => x.Restante > 0)
                    .ToList();
            }

            ViewBag.NecesidadesDisponibles = necesidadesDisponibles;
        }

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireRole("Usuario")]
    public IActionResult Submit(int idOrganizacion, int idPublicacion, int idNecesidad, int cantidadNumerica, string tipoAporte, string cantidad, string mensaje)
    {
        var usuarioId = HttpContext.Session.GetInt32("UsuarioId");
        if (!usuarioId.HasValue)
        {
            return RedirectToAction("Login", "Cuenta");
        }

        if (idPublicacion > 0)
        {
            if (idNecesidad <= 0 || cantidadNumerica <= 0)
            {
                TempData["DonacionError"] = "Seleccioná una necesidad y una cantidad válida.";
                return RedirectToAction("Index", "Donar", new { idOrganizacion, idPublicacion });
            }

            var publicacion = BD.ObtenerPublicacionPorId(idPublicacion);
            if (publicacion != null)
            {
                var detalleExistente = publicacion.NecesidadesDetalle.Any(n => n.IdNecesidad == idNecesidad && n.Restante > 0);

                if (!detalleExistente)
                {
                    var necesidadesDisponibles = BD.ObtenerNecesidadesLegacyPublicacion(publicacion, BD.ObtenerNecesidadesOrganizacion(idOrganizacion));
                    var seleccionada = necesidadesDisponibles.FirstOrDefault(n => n.IdNecesidad == idNecesidad);

                    if (seleccionada != null)
                    {
                        try
                        {
                            BD.RegistrarNecesidadesPublicacion(idPublicacion,
                                new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
                                {
                                    [seleccionada.Categoria] = seleccionada.CantidadSolicitada > 0
                                        ? seleccionada.CantidadSolicitada
                                        : 1
                                });
                        }
                        catch
                        {
                            // El procedimiento almacenado también puede crear la fila legacy como respaldo.
                        }
                    }
                }
            }

            var resultado = BD.RegistrarDonacionPublicacion(usuarioId.Value, idPublicacion, idNecesidad, cantidadNumerica, mensaje ?? string.Empty);
            if (resultado.Resultado != 1)
            {
                TempData["DonacionError"] = resultado.Mensaje;
                return RedirectToAction("Index", "Donar", new { idOrganizacion, idPublicacion });
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(tipoAporte))
            {
                TempData["DonacionError"] = "Seleccioná una necesidad habilitada por la organización.";
                return RedirectToAction("Index", "Donar", new { idOrganizacion, idPublicacion });
            }

            var necesidadesHabilitadas = BD.ObtenerNecesidadesOrganizacion(idOrganizacion);
            if (!necesidadesHabilitadas.Contains(tipoAporte, StringComparer.OrdinalIgnoreCase))
            {
                TempData["DonacionError"] = "La necesidad seleccionada no está habilitada por esta organización.";
                return RedirectToAction("Index", "Donar", new { idOrganizacion, idPublicacion });
            }

            if (string.IsNullOrWhiteSpace(cantidad))
            {
                TempData["DonacionError"] = "Ingresá la cantidad o el detalle del aporte.";
                return RedirectToAction("Index", "Donar", new { idOrganizacion, idPublicacion });
            }

            BD.RegistrarDonacion(usuarioId.Value, idOrganizacion, tipoAporte, cantidad, mensaje ?? string.Empty);
        }

        return RedirectToAction("Gracias", "Donar");
    }

    [RequireRole("Usuario")]
    public IActionResult Gracias()
    {
        return View();
    }
}
