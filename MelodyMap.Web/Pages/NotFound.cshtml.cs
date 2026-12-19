using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace MelodyMap.Web.Pages;

[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
[IgnoreAntiforgeryToken]
public class NotFoundModel : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int? Code { get; set; }

    public bool IsNotFound => Code is null or StatusCodes.Status404NotFound;

    public void OnGet()
    {
    }
}
