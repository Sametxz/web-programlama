using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class VeterinerController : Controller
    {
        private readonly AppDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public VeterinerController(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IActionResult> Index()
        {
            var veterinerler = await _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .Include(v => v.Musaitlikler)
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            return View(veterinerler);
        }

        [HttpGet]
        public async Task<IActionResult> Ekle()
        {
            await FormVerileriniYukleAsync();
            return View(new Veteriner());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(Veteriner veteriner, int[]? seciliHizmetler, string? sifre)
        {
            if (!ModelState.IsValid)
            {
                await FormVerileriniYukleAsync(veteriner.KlinikId);
                return View(veteriner);
            }

            if (!string.IsNullOrWhiteSpace(veteriner.Email) && !string.IsNullOrWhiteSpace(sifre))
            {
                var mevcutKullanici = await _userManager.FindByEmailAsync(veteriner.Email);
                if (mevcutKullanici == null)
                {
                    var yeniKullanici = new ApplicationUser
                    {
                        UserName = veteriner.Email,
                        Email = veteriner.Email,
                        AdSoyad = veteriner.AdSoyad,
                        PhoneNumber = veteriner.Telefon,
                        EmailConfirmed = true
                    };
                    var sonuc = await _userManager.CreateAsync(yeniKullanici, sifre);
                    if (sonuc.Succeeded)
                    {
                        await _userManager.AddToRoleAsync(yeniKullanici, "Veteriner");
                        veteriner.KullaniciId = yeniKullanici.Id;
                    }
                    else
                    {
                        foreach (var hata in sonuc.Errors)
                        {
                            ModelState.AddModelError(string.Empty, hata.Description);
                        }
                        await FormVerileriniYukleAsync(veteriner.KlinikId);
                        return View(veteriner);
                    }
                }
                else
                {
                    veteriner.KullaniciId = mevcutKullanici.Id;
                }
            }

            _context.Veterinerler.Add(veteriner);
            await _context.SaveChangesAsync();

            if (seciliHizmetler != null && seciliHizmetler.Length > 0)
            {
                foreach (var hizmetId in seciliHizmetler)
                {
                    _context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = veteriner.Id,
                        HizmetId = hizmetId
                    });
                }
                await _context.SaveChangesAsync();
            }

            TempData["Basari"] = "Veteriner hekim başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            await FormVerileriniYukleAsync(veteriner.KlinikId);
            ViewBag.SeciliHizmetIds = veteriner.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList();
            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, Veteriner veteriner, int[]? seciliHizmetler)
        {
            if (id != veteriner.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                await FormVerileriniYukleAsync(veteriner.KlinikId);
                ViewBag.SeciliHizmetIds = seciliHizmetler?.ToList() ?? new List<int>();
                return View(veteriner);
            }

            var kayit = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (kayit == null)
            {
                return NotFound();
            }

            kayit.AdSoyad = veteriner.AdSoyad;
            kayit.UzmanlikAlani = veteriner.UzmanlikAlani;
            kayit.Telefon = veteriner.Telefon;
            kayit.Email = veteriner.Email;
            kayit.KlinikId = veteriner.KlinikId;

            _context.VeterinerHizmetler.RemoveRange(kayit.VeterinerHizmetler);
            if (seciliHizmetler != null)
            {
                foreach (var hizmetId in seciliHizmetler)
                {
                    _context.VeterinerHizmetler.Add(new VeterinerHizmet
                    {
                        VeterinerId = kayit.Id,
                        HizmetId = hizmetId
                    });
                }
            }

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Veteriner bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var veteriner = await _context.Veterinerler.FindAsync(id);
            if (veteriner == null)
            {
                return NotFound();
            }

            var randevuVarMi = await _context.Randevular.AnyAsync(r => r.VeterinerId == id);
            if (randevuVarMi)
            {
                TempData["Hata"] = "Bu veterinere ait randevu kayıtları olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Veterinerler.Remove(veteriner);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Veteriner kaydı silindi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Musaitlikler(int id)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == id);

            if (veteriner == null)
            {
                return NotFound();
            }

            veteriner.Musaitlikler = veteriner.Musaitlikler
                .OrderBy(m => m.Gun)
                .ThenBy(m => m.BaslangicSaati)
                .ToList();

            return View(veteriner);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikEkle(int veterinerId, DayOfWeek gun, TimeSpan baslangicSaati, TimeSpan bitisSaati)
        {
            if (bitisSaati <= baslangicSaati)
            {
                TempData["Hata"] = "Bitiş saati başlangıç saatinden sonra olmalıdır.";
                return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
            }

            var cakismaVarMi = await _context.VeterinerMusaitlikler.AnyAsync(m =>
                m.VeterinerId == veterinerId &&
                m.Gun == gun &&
                m.BaslangicSaati < bitisSaati &&
                m.BitisSaati > baslangicSaati);

            if (cakismaVarMi)
            {
                TempData["Hata"] = "Bu gün ve saat aralığında zaten bir müsaitlik kaydı var.";
                return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
            }

            _context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = veterinerId,
                Gun = gun,
                BaslangicSaati = baslangicSaati,
                BitisSaati = bitisSaati
            });
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Müsaitlik saati eklendi.";
            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> MusaitlikSil(int id)
        {
            var musaitlik = await _context.VeterinerMusaitlikler.FindAsync(id);
            if (musaitlik == null)
            {
                return NotFound();
            }

            var veterinerId = musaitlik.VeterinerId;
            _context.VeterinerMusaitlikler.Remove(musaitlik);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Müsaitlik saati silindi.";
            return RedirectToAction(nameof(Musaitlikler), new { id = veterinerId });
        }

        private async Task FormVerileriniYukleAsync(int? seciliKlinikId = null)
        {
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", seciliKlinikId);
            ViewBag.Hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
        }
    }
}
