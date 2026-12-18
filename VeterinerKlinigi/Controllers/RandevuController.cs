using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;
using VeterinerKlinigi.ViewModels;

namespace VeterinerKlinigi.Controllers
{
    [Authorize]
    public class RandevuController : Controller
    {
        private readonly AppDbContext _context;
        private readonly IRandevuServisi _randevuServisi;

        public RandevuController(AppDbContext context, IRandevuServisi randevuServisi)
        {
            _context = context;
            _randevuServisi = randevuServisi;
        }

        private string? AktifKullaniciId() => User.FindFirstValue(ClaimTypes.NameIdentifier);

        public async Task<IActionResult> Index()
        {
            var kullaniciId = AktifKullaniciId();
            var randevular = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .Where(r => r.EvcilHayvan!.SahipId == kullaniciId)
                .OrderByDescending(r => r.TarihSaat)
                .ToListAsync();

            return View(randevular);
        }

        [HttpGet]
        public async Task<IActionResult> Detay(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!YetkiliMi(randevu))
            {
                return Forbid();
            }

            return View(randevu);
        }

        [HttpGet]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Olustur()
        {
            await FormListeleriniYukleAsync();
            return View(new RandevuOlusturViewModel());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Uye,Admin")]
        public async Task<IActionResult> Olustur(RandevuOlusturViewModel model)
        {
            if (!ModelState.IsValid)
            {
                await FormListeleriniYukleAsync();
                return View(model);
            }

            if (!TimeSpan.TryParse(model.Saat, out var saat))
            {
                ModelState.AddModelError("Saat", "Geçerli bir saat giriniz (Örn: 10:00).");
                await FormListeleriniYukleAsync();
                return View(model);
            }

            var kullaniciId = AktifKullaniciId() ?? string.Empty;
            var tarihSaat = model.Tarih.Date.Add(saat);

            var sonuc = await _randevuServisi.RandevuOlusturAsync(
                kullaniciId,
                User.IsInRole("Admin"),
                model.EvcilHayvanId,
                model.VeterinerId,
                model.HizmetId,
                tarihSaat);

            if (!sonuc.Basarili)
            {
                ModelState.AddModelError(string.Empty, sonuc.Mesaj);
                await FormListeleriniYukleAsync();
                return View(model);
            }

            TempData["Basari"] = sonuc.Mesaj;
            return User.IsInRole("Admin")
                ? RedirectToAction(nameof(Yonetim))
                : RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> UygunSaatler(int hizmetId, DateTime tarih)
        {
            var liste = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih);
            return Json(liste);
        }

        [HttpGet]
        public async Task<IActionResult> VeterinerProgrami(int veterinerId, int? hizmetId, DateTime? tarih)
        {
            var veteriner = await _context.Veterinerler
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null)
            {
                return NotFound();
            }

            string GunAdi(DayOfWeek gun) => gun switch
            {
                DayOfWeek.Monday => "Pazartesi",
                DayOfWeek.Tuesday => "Salı",
                DayOfWeek.Wednesday => "Çarşamba",
                DayOfWeek.Thursday => "Perşembe",
                DayOfWeek.Friday => "Cuma",
                DayOfWeek.Saturday => "Cumartesi",
                DayOfWeek.Sunday => "Pazar",
                _ => gun.ToString()
            };

            var haftalikProgram = veteriner.Musaitlikler
                .OrderBy(m => m.Gun == DayOfWeek.Sunday ? 7 : (int)m.Gun)
                .ThenBy(m => m.BaslangicSaati)
                .Select(m => new
                {
                    gun = GunAdi(m.Gun),
                    aralik = $"{m.BaslangicSaati:hh\\:mm} - {m.BitisSaati:hh\\:mm}"
                })
                .ToList();

            var hizmetVeriyorMu = !hizmetId.HasValue ||
                veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId.Value);

            var sureDakika = 30;
            if (hizmetId.HasValue)
            {
                var hizmet = await _context.Hizmetler.FindAsync(hizmetId.Value);
                if (hizmet != null)
                {
                    sureDakika = hizmet.SureDakika;
                }
            }

            var saatDurumlari = new List<object>();
            var oGunCalisiyorMu = false;

            if (tarih.HasValue && hizmetVeriyorMu)
            {
                var secilenGun = tarih.Value.Date;
                var ertesiGun = secilenGun.AddDays(1);

                var gunMusaitlikleri = veteriner.Musaitlikler
                    .Where(m => m.Gun == secilenGun.DayOfWeek)
                    .OrderBy(m => m.BaslangicSaati)
                    .ToList();

                oGunCalisiyorMu = gunMusaitlikleri.Any();

                if (oGunCalisiyorMu)
                {
                    var gunRandevulari = await _context.Randevular
                        .Where(r => r.VeterinerId == veterinerId &&
                                    r.TarihSaat >= secilenGun &&
                                    r.TarihSaat < ertesiGun &&
                                    r.Durum != RandevuDurumu.Reddedildi &&
                                    r.Durum != RandevuDurumu.IptalEdildi)
                        .ToListAsync();

                    foreach (var aralik in gunMusaitlikleri)
                    {
                        var suAn = aralik.BaslangicSaati;
                        var sure = TimeSpan.FromMinutes(sureDakika);

                        while (suAn + sure <= aralik.BitisSaati)
                        {
                            var baslangic = secilenGun.Add(suAn);
                            var bitis = baslangic.AddMinutes(sureDakika);
                            var gecmisMi = baslangic <= DateTime.Now;
                            var doluMu = gunRandevulari.Any(r =>
                                baslangic < r.TarihSaat.AddMinutes(r.SureDakika) &&
                                bitis > r.TarihSaat);

                            saatDurumlari.Add(new
                            {
                                saat = suAn.ToString(@"hh\:mm"),
                                dolu = doluMu,
                                gecmis = gecmisMi
                            });

                            suAn = suAn.Add(TimeSpan.FromMinutes(30));
                        }
                    }
                }
            }

            return Json(new
            {
                veterinerAdSoyad = veteriner.AdSoyad,
                uzmanlikAlani = veteriner.UzmanlikAlani,
                hizmetVeriyorMu,
                oGunCalisiyorMu,
                sureDakika,
                haftalikProgram,
                saatler = saatDurumlari
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Iptal(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin") && randevu.EvcilHayvan?.SahipId != AktifKullaniciId())
            {
                return Forbid();
            }

            if (randevu.Durum == RandevuDurumu.Tamamlandi)
            {
                TempData["Hata"] = "Tamamlanmış randevu iptal edilemez.";
                return RedirectToAction(nameof(Index));
            }

            randevu.Durum = RandevuDurumu.IptalEdildi;
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Randevu iptal edildi.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Yonetim()
        {
            var sorgu = _context.Randevular
                .Include(r => r.EvcilHayvan)
                    .ThenInclude(e => e!.Sahip)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .AsQueryable();

            if (User.IsInRole("Veteriner") && !User.IsInRole("Admin"))
            {
                var kullaniciId = AktifKullaniciId();
                sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == kullaniciId);
            }

            var randevular = await sorgu
                .OrderByDescending(r => r.TarihSaat)
                .ToListAsync();

            return View(randevular);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Onayla(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!YonetimYetkisiVarMi(randevu))
            {
                return Forbid();
            }

            randevu.Durum = RandevuDurumu.Onaylandi;
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Randevu onaylandı.";
            return RedirectToAction(nameof(Yonetim));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> Reddet(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!YonetimYetkisiVarMi(randevu))
            {
                return Forbid();
            }

            randevu.Durum = RandevuDurumu.Reddedildi;
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Randevu reddedildi.";
            return RedirectToAction(nameof(Yonetim));
        }

        [HttpGet]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotu(int id)
        {
            var randevu = await _context.Randevular
                .Include(r => r.EvcilHayvan)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!YonetimYetkisiVarMi(randevu))
            {
                return Forbid();
            }

            return View(randevu);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin,Veteriner")]
        public async Task<IActionResult> MuayeneNotu(int id, string? muayeneNotu)
        {
            var randevu = await _context.Randevular
                .Include(r => r.Veteriner)
                .FirstOrDefaultAsync(r => r.Id == id);

            if (randevu == null)
            {
                return NotFound();
            }

            if (!YonetimYetkisiVarMi(randevu))
            {
                return Forbid();
            }

            randevu.MuayeneNotu = muayeneNotu;
            randevu.Durum = RandevuDurumu.Tamamlandi;
            await _context.SaveChangesAsync();

            TempData["Basari"] = "Muayene notu kaydedildi ve randevu tamamlandı.";
            return RedirectToAction(nameof(Yonetim));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Sil(int id)
        {
            var randevu = await _context.Randevular.FindAsync(id);
            if (randevu == null)
            {
                return NotFound();
            }

            _context.Randevular.Remove(randevu);
            await _context.SaveChangesAsync();
            TempData["Basari"] = "Randevu kaydı silindi.";
            return RedirectToAction(nameof(Yonetim));
        }

        private bool YetkiliMi(Randevu randevu)
        {
            if (User.IsInRole("Admin")) return true;
            var kullaniciId = AktifKullaniciId();
            if (User.IsInRole("Veteriner") && randevu.Veteriner?.KullaniciId == kullaniciId) return true;
            return randevu.EvcilHayvan?.SahipId == kullaniciId;
        }

        private bool YonetimYetkisiVarMi(Randevu randevu)
        {
            if (User.IsInRole("Admin")) return true;
            return randevu.Veteriner?.KullaniciId == AktifKullaniciId();
        }

        private async Task FormListeleriniYukleAsync()
        {
            var kullaniciId = AktifKullaniciId();
            var hayvanSorgu = _context.EvcilHayvanlar.AsQueryable();
            if (!User.IsInRole("Admin"))
            {
                hayvanSorgu = hayvanSorgu.Where(e => e.SahipId == kullaniciId);
            }

            var hayvanlar = await hayvanSorgu.OrderBy(e => e.Ad).ToListAsync();
            var hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            var veterinerler = await _context.Veterinerler.OrderBy(v => v.AdSoyad).ToListAsync();

            ViewBag.Hayvanlar = new SelectList(hayvanlar, "Id", "Ad");
            ViewBag.Hizmetler = new SelectList(
                hizmetler.Select(h => new { h.Id, Metin = $"{h.Ad} ({h.SureDakika} dk - {h.Ucret:N0} TL)" }),
                "Id",
                "Metin");
            ViewBag.Veterinerler = new SelectList(veterinerler, "Id", "AdSoyad");
        }
    }
}
