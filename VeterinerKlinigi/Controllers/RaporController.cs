using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class RaporController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
