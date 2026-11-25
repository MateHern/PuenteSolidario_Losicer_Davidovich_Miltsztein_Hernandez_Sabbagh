using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ProgramacionXEfsi_Puente.Models;

namespace ProgramacionXEfsi_Puente.Controllers;

[AllowAnonymous]
public class MapaController : Controller
{
    public IActionResult Index()
    {
        try
        {
            var organizaciones = BD.ObtenerOrganizaciones()
                .Where(organizacion => organizacion.EsAprobado)
                .ToList();

            return View(organizaciones);
        }
        catch
        {
            return View(new List<Organizacion>());
        }
    }
}
