using Microsoft.AspNetCore.Mvc;

namespace DotNetNote.Controllers
{
    public class MissionController : Controller
    {
        public IActionResult Index()
        {
            return View();
        }
    }
}
