using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using MizanHukuk.Web.Pages.Models;

namespace MizanHukuk.Web.Pages.Randevu;

public sealed class OnayModel : PageModel
{
    public BookingConfirmation Confirmation { get; private set; } = null!;

    public IActionResult OnGet()
    {
        var confirmation = BookingConfirmation.ReadFrom(TempData);
        if (confirmation is null) return RedirectToPage("/Index", null, "randevu");

        Confirmation = confirmation;
        return Page();
    }
}
