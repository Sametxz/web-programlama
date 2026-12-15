using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Controllers.Api
{
    [ApiController]
    [Route("api/rapor")]
    public class RaporApiController : ControllerBase
    {
        private readonly AppDbContext _context;
        private readonly IRandevuServisi _randevuServisi;
        private readonly IAsiServisi _asiServisi;

        public RaporApiController(
            AppDbContext context,
            IRandevuServisi randevuServisi,
            IAsiServisi asiServisi)
        {
            _context = context;
            _randevuServisi = randevuServisi;
            _asiServisi = asiServisi;
        }

        [HttpGet("veterinerler")]
        public async Task<ActionResult<List<VeterinerDto>>> VeterinerleriGetir([FromQuery] string? uzmanlik)
        {
            var sorgu = _context.Veterinerler
                .Include(v => v.Klinik)
                .Include(v => v.VeterinerHizmetler)
                    .ThenInclude(vh => vh.Hizmet)
                .AsQueryable();

            if (!string.IsNullOrWhiteSpace(uzmanlik))
            {
                var aranan = uzmanlik.Trim().ToLower();
                sorgu = sorgu.Where(v => v.UzmanlikAlani.ToLower().Contains(aranan));
            }

            var liste = await sorgu
                .OrderBy(v => v.AdSoyad)
                .Select(v => new VeterinerDto
                {
                    Id = v.Id,
                    AdSoyad = v.AdSoyad,
                    UzmanlikAlani = v.UzmanlikAlani,
                    Telefon = v.Telefon,
                    Email = v.Email,
                    KlinikAdi = v.Klinik != null ? v.Klinik.Ad : "",
                    Hizmetler = v.VeterinerHizmetler
                        .Where(vh => vh.Hizmet != null)
                        .Select(vh => vh.Hizmet!.Ad)
                        .ToList()
                })
                .ToListAsync();

            return Ok(liste);
        }

        [HttpGet("uygun-hekimler")]
        public async Task<ActionResult<List<UygunHekimSaatDto>>> UygunHekimleriGetir(
            [FromQuery] int hizmetId,
            [FromQuery] DateTime? tarih)
        {
            if (hizmetId <= 0 || !tarih.HasValue)
            {
                return BadRequest(new { mesaj = "hizmetId ve tarih parametreleri zorunludur." });
            }

            var hizmetVarMi = await _context.Hizmetler.AnyAsync(h => h.Id == hizmetId);
            if (!hizmetVarMi)
            {
                return NotFound(new { mesaj = "Belirtilen hizmet bulunamadı." });
            }

            var sonuc = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih.Value);
            return Ok(sonuc);
        }

        [HttpGet("asi-gecmisi/{hayvanId:int}")]
        [Authorize]
        public async Task<ActionResult<AsiTakvimiDto>> AsiGecmisiniGetir(int hayvanId)
        {
            var hayvan = await _context.EvcilHayvanlar.FindAsync(hayvanId);
            if (hayvan == null)
            {
                return NotFound(new { mesaj = "Evcil hayvan bulunamadı." });
            }

            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var yetkiliMi = User.IsInRole("Admin") || User.IsInRole("Veteriner");

            if (!yetkiliMi && hayvan.SahipId != kullaniciId)
            {
                return Forbid();
            }

            var takvim = await _asiServisi.AsiTakvimiGetirAsync(hayvanId, kullaniciId, yetkiliMi);
            if (takvim == null)
            {
                return NotFound(new { mesaj = "Aşı bilgisi bulunamadı." });
            }

            return Ok(takvim);
        }

        [HttpGet("hizmet-ciro")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<List<HizmetCiroRaporDto>>> HizmetCiroRaporu()
        {
            var hizmetler = await _context.Hizmetler.OrderBy(h => h.Ad).ToListAsync();
            var randevular = await _context.Randevular.ToListAsync();

            var rapor = hizmetler
                .Select(h =>
                {
                    var hizmetRandevulari = randevular.Where(r => r.HizmetId == h.Id).ToList();
                    var gecerliRandevular = hizmetRandevulari
                        .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                        .ToList();

                    return new HizmetCiroRaporDto
                    {
                        HizmetId = h.Id,
                        HizmetAdi = h.Ad,
                        ToplamRandevuSayisi = hizmetRandevulari.Count,
                        OnayliVeyaTamamlananSayisi = gecerliRandevular.Count,
                        ToplamCiro = gecerliRandevular.Sum(r => r.Ucret)
                    };
                })
                .ToList();

            return Ok(rapor);
        }

        [HttpPost("randevu")]
        [Authorize]
        public async Task<ActionResult<RandevuOzetDto>> RandevuOlustur([FromBody] RandevuOlusturIstekDto istek)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var kullaniciId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
            var sonuc = await _randevuServisi.RandevuOlusturAsync(
                kullaniciId,
                User.IsInRole("Admin"),
                istek.EvcilHayvanId,
                istek.VeterinerId,
                istek.HizmetId,
                istek.TarihSaat);

            if (!sonuc.Basarili || sonuc.Randevu == null)
            {
                return BadRequest(new { mesaj = sonuc.Mesaj });
            }

            var dto = new RandevuOzetDto
            {
                Id = sonuc.Randevu.Id,
                EvcilHayvanId = sonuc.Randevu.EvcilHayvanId,
                VeterinerId = sonuc.Randevu.VeterinerId,
                HizmetId = sonuc.Randevu.HizmetId,
                TarihSaat = sonuc.Randevu.TarihSaat.ToString("yyyy-MM-dd HH:mm"),
                SureDakika = sonuc.Randevu.SureDakika,
                Ucret = sonuc.Randevu.Ucret,
                Durum = sonuc.Randevu.Durum.ToString()
            };

            return Created($"/Randevu/Detay/{dto.Id}", dto);
        }
    }
}
