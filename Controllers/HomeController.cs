using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using ProgramacionXEfsi_Puente.Models;

namespace ProgramacionXEfsi_Puente.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;

    public HomeController(ILogger<HomeController> logger)
    {
        _logger = logger;
    }

    public IActionResult Index()
    {
        var rol = HttpContext.Session.GetString("Rol");
        var isLoggedIn = !string.IsNullOrWhiteSpace(rol);

        ViewBag.IsLoggedIn = isLoggedIn;
        ViewBag.IsOng = string.Equals(rol, "Ong", StringComparison.OrdinalIgnoreCase);
        ViewBag.IsAdmin = string.Equals(rol, "Admin", StringComparison.OrdinalIgnoreCase);

        if (isLoggedIn)
        {
            if (string.Equals(rol, "Usuario", StringComparison.OrdinalIgnoreCase)
                || string.Equals(rol, "Admin", StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.UsuarioNombre = HttpContext.Session.GetString("UsuarioNombre") ?? "Usuario";
                ViewBag.UsuarioApellido = HttpContext.Session.GetString("UsuarioApellido") ?? "";
                ViewBag.UsuarioEmail = HttpContext.Session.GetString("UsuarioEmail") ?? "";
                ViewBag.UsuarioTelefono = HttpContext.Session.GetString("UsuarioTelefono") ?? "";
                ViewBag.UsuarioRedSocial = HttpContext.Session.GetString("UsuarioRedSocial") ?? "";
            }
            else if (string.Equals(rol, "Ong", StringComparison.OrdinalIgnoreCase))
            {
                ViewBag.UsuarioNombre = HttpContext.Session.GetString("OngNombre") ?? "ONG";
                ViewBag.UsuarioEmail = HttpContext.Session.GetString("OngEmail") ?? "";
                ViewBag.UsuarioTelefono = HttpContext.Session.GetString("OngTelefono") ?? "";
                ViewBag.OngDescripcion = HttpContext.Session.GetString("OngDescripcion") ?? "";
                ViewBag.OngDireccion = HttpContext.Session.GetString("OngDireccion") ?? "";
                ViewBag.OngBarrio = HttpContext.Session.GetString("OngBarrio") ?? "";
                ViewBag.OngNecesidades = HttpContext.Session.GetString("OngNecesidades") ?? "";
            }
        }

        ViewBag.ComentariosLanding = BD.ObtenerComentariosLanding();

        if (string.Equals(rol, "Usuario", StringComparison.OrdinalIgnoreCase)
            || string.Equals(rol, "Ong", StringComparison.OrdinalIgnoreCase))
        {
            var nombreComentario = string.Equals(rol, "Ong", StringComparison.OrdinalIgnoreCase)
                ? HttpContext.Session.GetString("OngNombre") ?? "ONG"
                : HttpContext.Session.GetString("UsuarioNombre") ?? "Usuario";

            ViewBag.YaComento = BD.UsuarioYaComentoLanding(nombreComentario, rol);
        }
        else
        {
            ViewBag.YaComento = false;
        }

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult AgregarComentario(string texto, int calificacion)
    {
        var rol = HttpContext.Session.GetString("Rol") ?? string.Empty;
        var puedeComentar = string.Equals(rol, "Usuario", StringComparison.OrdinalIgnoreCase)
            || string.Equals(rol, "Ong", StringComparison.OrdinalIgnoreCase);

        if (!puedeComentar)
        {
            return RedirectToAction("Login", "Cuenta");
        }

        if (string.IsNullOrWhiteSpace(texto))
        {
            TempData["ComentarioError"] = "Escribí un comentario antes de publicar.";
            return RedirectToAction(nameof(Index));
        }

        if (calificacion < 1 || calificacion > 5)
        {
            TempData["ComentarioError"] = "La calificación debe estar entre 1 y 5.";
            return RedirectToAction(nameof(Index));
        }

        var nombre = string.Equals(rol, "Ong", StringComparison.OrdinalIgnoreCase)
            ? HttpContext.Session.GetString("OngNombre") ?? "ONG"
            : HttpContext.Session.GetString("UsuarioNombre") ?? "Usuario";

        if (BD.UsuarioYaComentoLanding(nombre, rol))
        {
            TempData["ComentarioError"] = "Ya publicaste un comentario. Cada usuario u ONG puede comentar una sola vez.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            BD.AgregarComentarioLanding(nombre, rol, texto.Trim(), calificacion);
            TempData["ComentarioExito"] = "Tu comentario fue publicado.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo publicar un comentario en la landing page.");
            TempData["ComentarioError"] = "No se pudo publicar el comentario. Intentá nuevamente.";
        }

        return RedirectToAction(nameof(Index));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
