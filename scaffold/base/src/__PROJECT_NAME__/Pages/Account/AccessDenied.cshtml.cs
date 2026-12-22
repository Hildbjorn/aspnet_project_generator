using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace __ROOT_NAMESPACE__.Pages.Account;

[AllowAnonymous]
public sealed class AccessDeniedModel : PageModel
{
}
