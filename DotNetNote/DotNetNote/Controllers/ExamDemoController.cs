using Microsoft.AspNetCore.Mvc;

namespace DotNetNote.Controllers;

public class ExamDemoController : Controller
{
    public IActionResult Index() => View();
}
