using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProgramacionXEfsi_Puente.Models;

namespace ProgramacionXEfsi_Puente.Controllers;

[AllowAnonymous]
public class MapaController : Controller
{
    public IActionResult Index(int? idOrganizacion, int? idPublicacion)
    {
        try
        {
            var organizaciones = BD.ObtenerOrganizaciones()
                .Where(organizacion => organizacion.EsAprobado)
                .ToList();

            // Cuando se llega desde una publicación, el mapa debe mostrar sólo
            // la organización que la creó, aunque haya varias ONG en el catálogo.
            if (idPublicacion.HasValue)
            {
                var publicacion = BD.ObtenerPublicacionPorId(idPublicacion.Value);
                if (publicacion != null)
                {
                    idOrganizacion = publicacion.IdOrganizacion;
                    organizaciones = organizaciones
                        .Where(organizacion => organizacion.Id == idOrganizacion.Value)
                        .ToList();
                }
            }
            else if (idOrganizacion.HasValue)
            {
                organizaciones = organizaciones
                    .Where(organizacion => organizacion.Id == idOrganizacion.Value)
                    .ToList();
            }

            ViewBag.IdOrganizacion = idOrganizacion;
            ViewBag.IdPublicacion = idPublicacion;

            return View(organizaciones);
        }
        catch
        {
            return View(new List<Organizacion>());
        }
    }
}
