using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DotNetNote.Pages.RazorPages;

public class IndexModel : PageModel
{
    private readonly ILogger<IndexModel> _logger;

    public IndexModel(ILogger<IndexModel> logger)
    {
        _logger = logger;
    }

    public void OnGet()
    {
        _logger.LogInformation("Index page accessed");
    }
}
