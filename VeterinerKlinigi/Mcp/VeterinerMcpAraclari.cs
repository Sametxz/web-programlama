using System.ComponentModel;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.Services;

namespace VeterinerKlinigi.Mcp
{
    [McpServerToolType]
    public class VeterinerMcpAraclari
    {
        private readonly IRandevuServisi _randevuServisi;
        private readonly IAsiServisi _asiServisi;
        private readonly AppDbContext _context;
        private readonly IHttpContextAccessor _httpContextAccessor;

        private static readonly JsonSerializerOptions JsonAyar = new()
        {
            WriteIndented = true
        };

        public VeterinerMcpAraclari(
            IRandevuServisi randevuServisi,
            IAsiServisi asiServisi,
            AppDbContext context,
            IHttpContextAccessor httpContextAccessor)
        {
            _randevuServisi = randevuServisi;
            _asiServisi = asiServisi;
            _context = context;
            _httpContextAccessor = httpContextAccessor;
        }

        private (string? KullaniciId, bool AdminMi, bool YetkiliMi) AktifKullaniciBilgisi()
        {
            var user = _httpContextAccessor.HttpContext?.User;
            if (user?.Identity == null || !user.Identity.IsAuthenticated)
            {
                return (null, false, false);
            }

            var id = user.FindFirstValue(ClaimTypes.NameIdentifier);
            var adminMi = user.IsInRole("Admin");
            var yetkiliMi = adminMi || user.IsInRole("Veteriner");
            return (id, adminMi, yetkiliMi);
        }

        [McpServerTool(Name = "uygun_saatler")]
        [Description("Belirli bir hizmet ve tarih (yyyy-MM-dd) için boş olan veteriner hekimleri ve saatleri listeler.")]
        public async Task<string> UygunSaatler(
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Tarih (yyyy-MM-dd formatında, örn: 2026-12-21)")] string tarih)
        {
            var (kullaniciId, _, _) = AktifKullaniciBilgisi();
            if (string.IsNullOrEmpty(kullaniciId))
            {
                return "Bu aracı kullanmak için giriş yapmalısınız.";
            }

            if (!DateTime.TryParse(tarih, out var secilenTarih))
            {
                return "Tarih formatı geçersiz. Lütfen yyyy-MM-dd formatında giriniz (örn: 2026-12-21).";
            }

            var liste = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, secilenTarih);
            if (!liste.Any())
            {
                return $"{secilenTarih:yyyy-MM-dd} tarihinde seçilen hizmet için uygun saat bulunamadı.";
            }

            return JsonSerializer.Serialize(liste, JsonAyar);
        }

        [McpServerTool(Name = "asi_takvimi")]
        [Description("Giriş yapmış kullanıcının evcil hayvanının geçmiş ve yaklaşan aşı kayıtlarını getirir.")]
        public async Task<string> AsiTakvimi(
            [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi)
        {
            var (kullaniciId, _, yetkiliMi) = AktifKullaniciBilgisi();
            if (string.IsNullOrEmpty(kullaniciId))
            {
                return "Bu aracı kullanmak için giriş yapmalısınız.";
            }

            var takvim = await _asiServisi.HayvanAdinaGoreAsiTakvimiGetirAsync(hayvanAdi, kullaniciId, yetkiliMi);
            if (takvim == null)
            {
                return $"Size ait '{hayvanAdi}' isminde bir evcil hayvan bulunamadı.";
            }

            return JsonSerializer.Serialize(takvim, JsonAyar);
        }

        [McpServerTool(Name = "randevu_olustur")]
        [Description("Evcil hayvan için Bekliyor durumunda randevu oluşturur; saat çakışması veya müsaitlik sorunu varsa nedenini açıklar.")]
        public async Task<string> RandevuOlustur(
            [Description("Evcil hayvanın adı (örn: Pamuk)")] string hayvanAdi,
            [Description("Hizmet ID numarası")] int hizmetId,
            [Description("Veteriner hekim ID numarası")] int veterinerId,
            [Description("Tarih ve saat (yyyy-MM-dd HH:mm formatında, örn: 2026-12-21 10:00)")] string tarihSaat)
        {
            var (kullaniciId, adminMi, _) = AktifKullaniciBilgisi();
            if (string.IsNullOrEmpty(kullaniciId))
            {
                return "Bu aracı kullanmak için giriş yapmalısınız.";
            }

            if (!DateTime.TryParse(tarihSaat, out var secilenZaman))
            {
                return "Tarih/saat formatı geçersiz. Lütfen 'yyyy-MM-dd HH:mm' formatında giriniz.";
            }

            var aranan = hayvanAdi.Trim().ToLower();
            var hayvanSorgu = _context.EvcilHayvanlar.AsQueryable();
            if (!adminMi)
            {
                hayvanSorgu = hayvanSorgu.Where(e => e.SahipId == kullaniciId);
            }

            var hayvan = await hayvanSorgu.FirstOrDefaultAsync(e => e.Ad.ToLower() == aranan);
            if (hayvan == null)
            {
                return $"Size ait '{hayvanAdi}' isminde bir evcil hayvan bulunamadı.";
            }

            var sonuc = await _randevuServisi.RandevuOlusturAsync(
                kullaniciId,
                adminMi,
                hayvan.Id,
                veterinerId,
                hizmetId,
                secilenZaman);

            if (!sonuc.Basarili)
            {
                return $"Randevu oluşturulamadı: {sonuc.Mesaj}";
            }

            return JsonSerializer.Serialize(new
            {
                basarili = true,
                mesaj = sonuc.Mesaj,
                randevuId = sonuc.Randevu?.Id,
                hayvan = hayvan.Ad,
                tarihSaat = sonuc.Randevu?.TarihSaat.ToString("yyyy-MM-dd HH:mm"),
                durum = sonuc.Randevu?.Durum.ToString()
            }, JsonAyar);
        }
    }
}
