using Microsoft.AspNetCore.Mvc.RazorPages;

namespace WebApplication3.Pages.Shapes;

public sealed class IndexModel : PageModel
{
    public bool IsAdmin => User?.IsInRole("Admin") == true;

    public void OnGet()
    {
    }
}