using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;

namespace VeterinerKlinigi.Services
{
    public interface IAsiServisi
    {
        Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(int evcilHayvanId, string kullaniciId, bool yetkiliMi);
        Task<AsiTakvimiDto?> HayvanAdinaGoreAsiTakvimiGetirAsync(string hayvanAdi, string kullaniciId, bool yetkiliMi);
    }

    public class AsiServisi : IAsiServisi
    {
        private readonly AppDbContext _context;

        public AsiServisi(AppDbContext context)
        {
            _context = context;
        }

        public async Task<AsiTakvimiDto?> AsiTakvimiGetirAsync(int evcilHayvanId, string kullaniciId, bool yetkiliMi)
        {
            var hayvan = await _context.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

            if (hayvan == null)
            {
                return null;
            }

            if (!yetkiliMi && hayvan.SahipId != kullaniciId)
            {
                return null;
            }

            return DtoOlustur(hayvan);
        }

        public async Task<AsiTakvimiDto?> HayvanAdinaGoreAsiTakvimiGetirAsync(string hayvanAdi, string kullaniciId, bool yetkiliMi)
        {
            var aranan = hayvanAdi.Trim().ToLower();
            var sorgu = _context.EvcilHayvanlar
                .Include(e => e.AsiKayitlari)
                .AsQueryable();

            if (!yetkiliMi)
            {
                sorgu = sorgu.Where(e => e.SahipId == kullaniciId);
            }

            var hayvan = await sorgu.FirstOrDefaultAsync(e => e.Ad.ToLower() == aranan);
            if (hayvan == null)
            {
                return null;
            }

            return DtoOlustur(hayvan);
        }

        private static AsiTakvimiDto DtoOlustur(Models.EvcilHayvan hayvan)
        {
            var bugun = DateTime.Today;

            var gecmis = hayvan.AsiKayitlari
                .OrderByDescending(a => a.YapildigiTarih)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    SonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                    Notlar = a.Notlar
                })
                .ToList();

            var yaklasan = hayvan.AsiKayitlari
                .Where(a => a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value >= bugun)
                .OrderBy(a => a.SonrakiDozTarihi)
                .Select(a => new AsiKaydiDto
                {
                    Id = a.Id,
                    AsiAdi = a.AsiAdi,
                    YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
                    SonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
                    Notlar = a.Notlar
                })
                .ToList();

            return new AsiTakvimiDto
            {
                EvcilHayvanId = hayvan.Id,
                HayvanAdi = hayvan.Ad,
                Tur = hayvan.Tur,
                GecmisAsilar = gecmis,
                YaklasanAsilar = yaklasan
            };
        }
    }
}
