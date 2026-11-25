using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProgramacionXEfsi_Puente.Models;

namespace ProgramacionXEfsi_Puente.Controllers;

[AllowAnonymous]
public class CatalogoController : Controller
{
    public IActionResult Index(string? categoria, string? ubicacion, string? busqueda)
    {
        try
        {
            var publicaciones = BD.ObtenerPublicacionesFiltradas(categoria, ubicacion, busqueda);
            foreach (var publicacion in publicaciones)
            {
                publicacion.NecesidadesDetalle = BD.ObtenerNecesidadesPublicacion(publicacion.Id);
            }

            publicaciones = publicaciones
                .Where(publicacion => publicacion.NecesidadesDetalle.Count == 0
                    || publicacion.NecesidadesDetalle.Any(necesidad => necesidad.Restante > 0))
                .ToList();

            ViewBag.Categorias = BD.ObtenerCategoriasNecesidad();
            ViewBag.Provincias = BD.ObtenerProvincias();
            ViewBag.CategoriaSeleccionada = categoria ?? string.Empty;
            ViewBag.UbicacionSeleccionada = ubicacion ?? string.Empty;
            ViewBag.Busqueda = busqueda ?? string.Empty;
            return View(publicaciones);
        }
        catch
        {
            var publicaciones = BD.ObtenerTodasPublicacionesPublicadas();

            foreach (var publicacion in publicaciones)
            {
                publicacion.NecesidadesDetalle = BD.ObtenerNecesidadesPublicacion(publicacion.Id);
            }

            if (!string.IsNullOrWhiteSpace(busqueda))
            {
                publicaciones = publicaciones
                    .Where(p => $"{p.Titulo} {p.Descripcion} {p.NombreOrganizacion} {p.Ubicacion}"
                        .Contains(busqueda, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }

            publicaciones = publicaciones
                .Where(publicacion => publicacion.NecesidadesDetalle.Count == 0
                    || publicacion.NecesidadesDetalle.Any(necesidad => necesidad.Restante > 0))
                .ToList();

            ViewBag.Categorias = BD.ObtenerCategoriasNecesidad();
            ViewBag.Provincias = BD.ObtenerProvincias();
            ViewBag.CategoriaSeleccionada = categoria ?? string.Empty;
            ViewBag.UbicacionSeleccionada = ubicacion ?? string.Empty;
            ViewBag.Busqueda = busqueda ?? string.Empty;
            return View(publicaciones);
        }
    }

    public IActionResult Detalle(int id)
    {
        try
        {
            var publicacion = BD.ObtenerPublicacionPorId(id);
            if (publicacion == null)
            {
                return NotFound();
            }

            return View(publicacion);
        }
        catch
        {
            return NotFound();
        }
    }
}
