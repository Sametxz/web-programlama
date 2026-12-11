using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class EvcilHayvanController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IWebHostEnvironment _env;

        public EvcilHayvanController(AppDbContext context, IWebHostEnvironment env)
        {
            _context = context;
            _env = env;
        }

        private string? AktifKullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

        public async Task<IActionResult> Index()
        {
            var kullaniciId = AktifKullaniciId();
            var sorgu = _context.EvcilHayvanlar
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari)
                .AsQueryable();

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner"))
            {
                sorgu = sorgu.Where(e => e.SahipId == kullaniciId);
            }

            var liste = await sorgu.OrderBy(e => e.Ad).ToListAsync();
            return View(liste);
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.Sahip)
                .Include(e => e.AsiKayitlari.OrderByDescending(a => a.YapildigiTarih))
                .Include(e => e.Randevular.OrderByDescending(r => r.TarihSaat))
                    .ThenInclude(r => r.Veteriner)
                .Include(e => e.Randevular)
                    .ThenInclude(r => r.Hizmet)
                .FirstOrDefaultAsync(e => e.Id == id);

            if (hayvan == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && !User.IsInRole("Veteriner") && hayvan.SahipId != AktifKullaniciId())
            {
                return Forbid();
            }

            return View(hayvan);
        }

        [HttpGet]
        [Authorize(Roles = "Uye,Admin")]
        public IActionResult Ekle()
        {
            return View(new EvcilHayvan());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Ekle(EvcilHayvan hayvan, IFormFile? fotograf)
        {
            var kullaniciId = AktifKullaniciId();
            if (string.IsNullOrEmpty(kullaniciId))
            {
                return Challenge();
            }

            hayvan.SahipId = kullaniciId;
            ModelState.Remove(nameof(hayvan.SahipId));

            if (hayvan.DogumTarihi > DateTime.Today)
            {
                ModelState.AddModelError("DogumTarihi", "Doğum tarihi bugünden ileri olamaz.");
            }

            if (!ModelState.IsValid)
            {
                return View(hayvan);
            }

            if (fotograf != null && fotograf.Length > 0)
            {
                var fotoYolu = await FotografKaydetAsync(fotograf);
                if (fotoYolu == null)
                {
                    ModelState.AddModelError(string.Empty, "Sadece .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir (maks. 5 MB).");
                    return View(hayvan);
                }
                hayvan.FotoYolu = fotoYolu;
            }

            _context.EvcilHayvanlar.Add(hayvan);
            await _context.SaveChangesAsync();

            TempData["Basari"] = $"{hayvan.Ad} başarıyla kaydedildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Duzenle(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && hayvan.SahipId != AktifKullaniciId())
            {
                return Forbid();
            }

            return View(hayvan);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Duzenle(int id, EvcilHayvan hayvan, IFormFile? fotograf)
        {
            if (id != hayvan.Id)
            {
                return NotFound();
            }

            var kayit = await _context.EvcilHayvanlar.FindAsync(id);
            if (kayit == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && kayit.SahipId != AktifKullaniciId())
            {
                return Forbid();
            }

            ModelState.Remove(nameof(hayvan.SahipId));

            if (hayvan.DogumTarihi > DateTime.Today)
            {
                ModelState.AddModelError("DogumTarihi", "Doğum tarihi bugünden ileri olamaz.");
            }

            if (!ModelState.IsValid)
            {
                hayvan.FotoYolu = kayit.FotoYolu;
                return View(hayvan);
            }

            if (fotograf != null && fotograf.Length > 0)
            {
                var fotoYolu = await FotografKaydetAsync(fotograf);
                if (fotoYolu == null)
                {
                    ModelState.AddModelError(string.Empty, "Sadece .jpg, .jpeg, .png veya .webp dosyaları yüklenebilir (maks. 5 MB).");
                    hayvan.FotoYolu = kayit.FotoYolu;
                    return View(hayvan);
                }
                kayit.FotoYolu = fotoYolu;
            }

            kayit.Ad = hayvan.Ad;
            kayit.Tur = hayvan.Tur;
            kayit.Irk = hayvan.Irk;
            kayit.DogumTarihi = hayvan.DogumTarihi;
            kayit.Kilo = hayvan.Kilo;

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Evcil hayvan bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Sil(int id)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(id);
            if (hayvan == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && hayvan.SahipId != AktifKullaniciId())
            {
                return Forbid();
            }

            var randevuVarMi = await _context.Randevular.AnyAsync(r => r.EvcilHayvanId == id);
            if (randevuVarMi)
            {
                TempData["Hata"] = "Randevu kaydı bulunan evcil hayvan silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.EvcilHayvanlar.Remove(hayvan);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Evcil hayvan kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        private async Task<string?> FotografKaydetAsync(IFormFile dosya)
        {
            string[] izinliUzantilar = { ".jpg", ".jpeg", ".png", ".webp" };
            var uzanti = Path.GetExtension(dosya.FileName).ToLowerInvariant();

            if (!izinliUzantilar.Contains(uzanti) || dosya.Length > 5 * 1024 * 1024)
            {
                return null;
            }

            var klasor = Path.Combine(_env.WebRootPath, "uploads", "hayvanlar");
            Directory.CreateDirectory(klasor);

            var dosyaAdi = $"{Guid.NewGuid()}{uzanti}";
            var tamYol = Path.Combine(klasor, dosyaAdi);

            using (var akis = new FileStream(tamYol, FileMode.Create))
            {
                await dosya.CopyToAsync(akis);
            }

            return $"/uploads/hayvanlar/{dosyaAdi}";
        }
    }
}
