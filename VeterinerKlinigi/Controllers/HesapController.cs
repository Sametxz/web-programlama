using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    public class HesapController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;

        public HesapController(UserManager<ApplicationUser> userManager, SignInManager<ApplicationUser> signInManager)
        {
            _userManager = userManager;
            _signInManager = signInManager;
        }

        [HttpGet]
        public IActionResult Kayit()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Kayit(KayitViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var kullanici = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                AdSoyad = model.AdSoyad,
                PhoneNumber = model.Telefon,
                McpApiKey = Guid.NewGuid().ToString("N")
            };

            var sonuc = await _userManager.CreateAsync(kullanici, model.Sifre);
            if (sonuc.Succeeded)
            {
                await _userManager.AddToRoleAsync(kullanici, "Uye");
                await _signInManager.SignInAsync(kullanici, isPersistent: false);
                TempData["Basari"] = "Kaydınız başarıyla oluşturuldu, hoş geldiniz!";
                return RedirectToAction("Index", "Home");
            }

            foreach (var hata in sonuc.Errors)
            {
                ModelState.AddModelError(string.Empty, hata.Description);
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Giris(string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Giris(GirisViewModel model, string? returnUrl = null)
        {
            ViewBag.ReturnUrl = returnUrl;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            var sonuc = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Sifre,
                model.BeniHatirla,
                lockoutOnFailure: false);

            if (sonuc.Succeeded)
            {
                if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
                {
                    return Redirect(returnUrl);
                }
                return RedirectToAction("Index", "Home");
            }

            ModelState.AddModelError(string.Empty, "E-posta veya şifre hatalı.");
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Cikis()
        {
            await _signInManager.SignOutAsync();
            TempData["Basari"] = "Çıkış yapıldı.";
            return RedirectToAction("Index", "Home");
        }

        [HttpGet]
        public IActionResult Yetkisiz()
        {
            return View();
        }

        [HttpGet]
        [Authorize]
        public async Task<IActionResult> McpBilgilerim()
        {
            var kullanici = await _userManager.GetUserAsync(User);
            if (kullanici == null)
            {
                return Challenge();
            }

            if (string.IsNullOrEmpty(kullanici.McpApiKey))
            {
                kullanici.McpApiKey = Guid.NewGuid().ToString("N");
                await _userManager.UpdateAsync(kullanici);
            }

            ViewBag.McpUrl = $"{Request.Scheme}://{Request.Host}/mcp";
            ViewBag.McpApiKey = kullanici.McpApiKey;
            return View();
        }

        [HttpPost]
        [Authorize]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> McpAnahtariYenile()
        {
            var kullanici = await _userManager.GetUserAsync(User);
            if (kullanici == null)
            {
                return Challenge();
            }

            kullanici.McpApiKey = Guid.NewGuid().ToString("N");
            await _userManager.UpdateAsync(kullanici);

            TempData["Basari"] = "Yeni MCP anahtarınız oluşturuldu.";
            return RedirectToAction(nameof(McpBilgilerim));
        }
    }
}
