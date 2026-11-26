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
