using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Web.Data;

namespace VetKlinik.Web.Controllers;

[Authorize(Roles = DbSeeder.AdminRolu)]
public class RaporController : Controller
{
    public IActionResult Index() => View();
}