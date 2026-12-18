using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Auth
{
    public class BasicAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public const string SchemeName = "Basic";
        private readonly UserManager<ApplicationUser> _userManager;

        public BasicAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder,
            UserManager<ApplicationUser> userManager)
            : base(options, logger, encoder)
        {
            _userManager = userManager;
        }

        protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue("Authorization", out var headerDegeri))
            {
                return AuthenticateResult.NoResult();
            }

            if (!AuthenticationHeaderValue.TryParse(headerDegeri, out var authHeader) ||
                string.IsNullOrEmpty(authHeader.Parameter))
            {
                return AuthenticateResult.NoResult();
            }

            ApplicationUser? kullanici = null;

            if ("Bearer".Equals(authHeader.Scheme, StringComparison.OrdinalIgnoreCase))
            {
                var token = authHeader.Parameter.Trim();
                kullanici = await _userManager.Users.FirstOrDefaultAsync(u => u.McpApiKey == token);
                if (kullanici == null)
                {
                    return AuthenticateResult.Fail("Geçersiz MCP anahtarı.");
                }
            }
            else if (SchemeName.Equals(authHeader.Scheme, StringComparison.OrdinalIgnoreCase))
            {
                string cozulmus;
                try
                {
                    cozulmus = Encoding.UTF8.GetString(Convert.FromBase64String(authHeader.Parameter));
                }
                catch
                {
                    return AuthenticateResult.Fail("Geçersiz Authorization başlığı.");
                }

                var parcalar = cozulmus.Split(':', 2);
                if (parcalar.Length != 2)
                {
                    return AuthenticateResult.Fail("E-posta ve şifre formatı hatalı.");
                }

                kullanici = await _userManager.FindByEmailAsync(parcalar[0]);
                if (kullanici == null || !await _userManager.CheckPasswordAsync(kullanici, parcalar[1]))
                {
                    return AuthenticateResult.Fail("E-posta veya şifre hatalı.");
                }
            }
            else
            {
                return AuthenticateResult.NoResult();
            }

            var roller = await _userManager.GetRolesAsync(kullanici);
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, kullanici.Id),
                new Claim(ClaimTypes.Name, kullanici.Email ?? kullanici.UserName ?? ""),
                new Claim(ClaimTypes.Email, kullanici.Email ?? "")
            };

            foreach (var rol in roller)
            {
                claims.Add(new Claim(ClaimTypes.Role, rol));
            }

            var kimlik = new ClaimsIdentity(claims, SchemeName);
            var principal = new ClaimsPrincipal(kimlik);
            var bilet = new AuthenticationTicket(principal, SchemeName);

            return AuthenticateResult.Success(bilet);
        }

        protected override Task HandleChallengeAsync(AuthenticationProperties properties)
        {
            Response.Headers.WWWAuthenticate = "Bearer realm=\"VeterinerKlinigi MCP\"";
            Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
    }
}
