using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Controllers
{
    [Authorize(Roles = "Admin")]
    public class HizmetController : Controller
    {
        private readonly AppDbContext _context;

        public HizmetController(AppDbContext context)
        {
            _context = context;
        }

        public async Task<IActionResult> Index()
        {
            var hizmetler = await _context.Hizmetler
                .Include(h => h.Klinik)
                .OrderBy(h => h.Ad)
                .ToListAsync();
            return View(hizmetler);
        }

        [HttpGet]
        public async Task<IActionResult> Ekle()
        {
            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad");
            return View(new Hizmet { SureDakika = 30 });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Ekle(Hizmet hizmet)
        {
            if (!ModelState.IsValid)
            {
                ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", hizmet.KlinikId);
                return View(hizmet);
            }

            _context.Hizmetler.Add(hizmet);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Hizmet başarıyla eklendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Duzenle(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", hizmet.KlinikId);
            return View(hizmet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Duzenle(int id, Hizmet hizmet)
        {
            if (id != hizmet.Id)
            {
                return NotFound();
            }

            if (!ModelState.IsValid)
            {
                ViewBag.Klinikler = new SelectList(await _context.Klinikler.ToListAsync(), "Id", "Ad", hizmet.KlinikId);
                return View(hizmet);
            }

            _context.Update(hizmet);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Hizmet bilgileri güncellendi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Sil(int id)
        {
            var hizmet = await _context.Hizmetler.FindAsync(id);
            if (hizmet == null)
            {
                return NotFound();
            }

            var randevuVarMi = await _context.Randevular.AnyAsync(r => r.HizmetId == id);
            if (randevuVarMi)
            {
                TempData["Hata"] = "Bu hizmete ait randevu kayıtları olduğu için silinemez.";
                return RedirectToAction(nameof(Index));
            }

            _context.Hizmetler.Remove(hizmet);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Hizmet silindi.";
            return RedirectToAction(nameof(Index));
        }
    }
}
