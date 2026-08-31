using Microsoft.AspNetCore.Mvc;

namespace WedInvite.Web.Controllers;

public sealed class ErrorController : Controller
{
    [HttpGet]
    [ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
    public IActionResult Index(int? id)
    {
        ViewData["StatusCode"] = id;
        return View();
    }
}
