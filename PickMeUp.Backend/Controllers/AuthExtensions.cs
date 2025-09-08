using System.Security.Claims;

namespace PickMeUp.Backend.Controllers
{

    public static class AuthExtensions
    {
        public static int GetUserId(this ClaimsPrincipal user)
        {
            var v = user.FindFirstValue(ClaimTypes.NameIdentifier) ?? user.FindFirstValue("sub");
            return int.Parse(v!);
        }
    }
}
