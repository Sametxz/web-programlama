using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class AsiController : Controller
    {
        private readonly AppDbContext _context;

        public AsiController(AppDbContext context)
        {
            _context = context;
        }

        private string? AktifKullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier);
        private bool YoneticiVeyaHekimMi() => User.IsInRole("Admin") || User.IsInRole("Veteriner");

        public async Task<IActionResult> Index()
        {
            var kullaniciId = AktifKullaniciId();
            var sorgu = _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .AsQueryable();

            if (!YoneticiVeyaHekimMi())
            {
                sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipId == kullaniciId);
            }

            var liste = await sorgu
                .OrderByDescending(a => a.YapildigiTarih)
                .ToListAsync();

            return View(liste);
        }

        [HttpGet]
        public async Task<IActionResult> Ekle(int? evcilHayvanId)
        {
            var hayvanlar = await YetkiliHayvanlariGetirAsync();
            if (!hayvanlar.Any())
            {
                TempData["Hata"] = "Önce en az bir evcil hayvan kaydı eklemelisiniz.";
                return RedirectToAction("Index", "EvcilHayvan");
            }

            if (evcilHayvanId.HasValue && !hayvanlar.Any(h => h.Id == evcilHayvanId.Value))
            {
                return Forbid();
            }

            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", evcilHayvanId);
            var model = new AsiKaydi
            {
                EvcilHayvanId = evcilHayvanId ?? hayvanlar.First().Id,
                YapildigiTarih = DateTime.Today
            };
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(AsiKaydi asi)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(asi.EvcilHayvanId);
            if (hayvan == null)
            {
                return NotFound();
            }

            if (!YoneticiVeyaHekimMi() && hayvan.SahipId != AktifKullaniciId())
            {
                return Forbid();
            }

            if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi.Value < asi.YapildigiTarih)
            {
                ModelState.AddModelError("SonrakiDozTarihi", "Sonraki doz tarihi, yapıldığı tarihten önce olamaz.");
            }

            if (!ModelState.IsValid)
            {
                var hayvanlar = await YetkiliHayvanlariGetirAsync();
                ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", asi.EvcilHayvanId);
                return View(asi);
            }

            _context.AsiKayitlari.Add(asi);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Aşı kaydı eklendi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = asi.EvcilHayvanId });
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
            {
                return NotFound();
            }

            if (!YoneticiVeyaHekimMi() && asi.EvcilHayvan?.SahipId != AktifKullaniciId())
            {
                return Forbid();
            }

            var hayvanlar = await YetkiliHayvanlariGetirAsync();
            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", asi.EvcilHayvanId);
            return View(asi);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, AsiKaydi asi)
        {
            if (id != asi.Id)
            {
                return NotFound();
            }

            var kayit = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (kayit == null)
            {
                return NotFound();
            }

            if (!YoneticiVeyaHekimMi() && kayit.EvcilHayvan?.SahipId != AktifKullaniciId())
            {
                return Forbid();
            }

            var hedefHayvan = await _context.EvcilHayvanlar.FindAsync(asi.EvcilHayvanId);
            if (hedefHayvan == null)
            {
                return NotFound();
            }

            if (!YoneticiVeyaHekimMi() && hedefHayvan.SahipId != AktifKullaniciId())
            {
                return Forbid();
            }

            if (asi.SonrakiDozTarihi.HasValue && asi.SonrakiDozTarihi.Value < asi.YapildigiTarih)
            {
                ModelState.AddModelError("SonrakiDozTarihi", "Sonraki doz tarihi, yapıldığı tarihten önce olamaz.");
            }

            if (!ModelState.IsValid)
            {
                var hayvanlar = await YetkiliHayvanlariGetirAsync();
                ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad", asi.EvcilHayvanId);
                return View(asi);
            }

            kayit.EvcilHayvanId = asi.EvcilHayvanId;
            kayit.AsiAdi = asi.AsiAdi;
            kayit.YapildigiTarih = asi.YapildigiTarih;
            kayit.SonrakiDozTarihi = asi.SonrakiDozTarihi;
            kayit.Notlar = asi.Notlar;

            await _context.SaveChangesAsync();
            TempData["Basari"] = "Aşı kaydı güncellendi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = kayit.EvcilHayvanId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var asi = await _context.AsiKayitlari
                .Include(a => a.EvcilHayvan)
                .FirstOrDefaultAsync(a => a.Id == id);

            if (asi == null)
            {
                return NotFound();
            }

            if (!YoneticiVeyaHekimMi() && asi.EvcilHayvan?.SahipId != AktifKullaniciId())
            {
                return Forbid();
            }

            var hayvanId = asi.EvcilHayvanId;
            _context.AsiKayitlari.Remove(asi);
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Aşı kaydı silindi.";
            return RedirectToAction("Detay", "EvcilHayvan", new { id = hayvanId });
        }

        private async Task<List<EvcilHayvan>> YetkiliHayvanlariGetirAsync()
        {
            var kullaniciId = AktifKullaniciId();
            var sorgu = _context.EvcilHayvanlar.AsQueryable();

            if (!YoneticiVeyaHekimMi())
            {
                sorgu = sorgu.Where(e => e.SahipId == kullaniciId);
            }

            return await sorgu.OrderBy(e => e.Ad).ToListAsync();
        }
    }
}
