using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class KlinikController : Controller
    {
        private readonly AppDbContext _context;

        public KlinikController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var klinikler = await _context.Klinikler.OrderBy(k => k.Ad).ToListAsync();
            return View(klinikler);
        }

        [HttpGet]
        public IActionResult Ekle()
        {
            return View(new Klinik());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(Klinik klinik)
        {
            if (klinik.KapanisSaati <= klinik.AcilisSaati)
            {
                ModelState.AddModelError("KapanisSaati", "Kapanış saati açılış saatinden sonra olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                return View(klinik);
            }

            _context.Klinikler.Add(klinik);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Klinik başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var klinik = await _context.Klinikler.FindAsync(id);
            if (klinik == null)
            {
                return NotFound();
            }
            return View(klinik);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, Klinik klinik)
        {
            if (id != klinik.Id)
            {
                return NotFound();
            }

            if (klinik.KapanisSaati <= klinik.AcilisSaati)
            {
                ModelState.AddModelError("KapanisSaati", "Kapanış saati açılış saatinden sonra olmalıdır.");
            }

            if (!ModelState.IsValid)
            {
                return View(klinik);
            }

            _context.Update(klinik);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Klinik bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var klinik = await _context.Klinikler
                .Include(k => k.Hizmetler)
                .Include(k => k.Veterinerler)
                .FirstOrDefaultAsync(k => k.Id == id);

            if (klinik == null)
            {
                return NotFound();
            }

            if (klinik.Hizmetler.Any() || klinik.Veterinerler.Any())
            {
                TempData["Hata"] = "Bu kliniğe bağlı hizmet veya veteriner bulunduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Klinikler.Remove(klinik);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Klinik silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
