using System.Security.Claims;

namespace SystemQMS.Extensions
{
    public static class ClaimsPrincipalExtensions
    {
        public static bool TryGetUnitId(this ClaimsPrincipal principal, out int unitId)
        {
            var value = principal.FindFirst("UnitId")?.Value
                ?? principal.FindFirst("unitId")?.Value;

            return int.TryParse(value, out unitId) && unitId > 0;
        }

        public static bool TryGetUserId(this ClaimsPrincipal principal, out int userId)
        {
            var value = principal.FindFirst("UserId")?.Value
                ?? principal.FindFirst(ClaimTypes.NameIdentifier)?.Value
                ?? principal.FindFirst("userId")?.Value;

            return int.TryParse(value, out userId) && userId > 0;
        }
    }
}
