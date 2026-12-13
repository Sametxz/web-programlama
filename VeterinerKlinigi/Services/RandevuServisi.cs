using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Data;
using VeterinerKlinigi.DTOs;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Services
{
    public interface IRandevuServisi
    {
        Task<List<UygunHekimSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih);
        Task<RandevuIslemSonucu> RandevuOlusturAsync(
            string kullaniciId,
            bool adminMi,
            int evcilHayvanId,
            int veterinerId,
            int hizmetId,
            DateTime tarihSaat);
    }

    public class RandevuServisi : IRandevuServisi
    {
        private readonly AppDbContext _context;

        public RandevuServisi(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<UygunHekimSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih)
        {
            var sonuc = new List<UygunHekimSaatDto>();

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return sonuc;
            }

            var gun = tarih.Date;
            var ertesiGun = gun.AddDays(1);

            var veterinerler = await _context.Veterinerler
                .Include(v => v.Musaitlikler)
                .Include(v => v.VeterinerHizmetler)
                .Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
                .OrderBy(v => v.AdSoyad)
                .ToListAsync();

            var gunlukRandevular = await _context.Randevular
                .Where(r => r.TarihSaat >= gun &&
                            r.TarihSaat < ertesiGun &&
                            r.Durum != RandevuDurumu.Reddedildi &&
                            r.Durum != RandevuDurumu.IptalEdildi)
                .ToListAsync();

            foreach (var vet in veterinerler)
            {
                var gunMusaitlikleri = vet.Musaitlikler
                    .Where(m => m.Gun == gun.DayOfWeek)
                    .OrderBy(m => m.BaslangicSaati)
                    .ToList();

                if (!gunMusaitlikleri.Any())
                {
                    continue;
                }

                var vetRandevulari = gunlukRandevular.Where(r => r.VeterinerId == vet.Id).ToList();
                var bosSaatler = new List<string>();

                foreach (var aralik in gunMusaitlikleri)
                {
                    var suAn = aralik.BaslangicSaati;
                    var sure = TimeSpan.FromMinutes(hizmet.SureDakika);

                    while (suAn + sure <= aralik.BitisSaati)
                    {
                        var baslangic = gun.Add(suAn);
                        var bitis = baslangic.AddMinutes(hizmet.SureDakika);

                        if (baslangic > DateTime.Now)
                        {
                            var cakismaVar = vetRandevulari.Any(r =>
                                baslangic < r.TarihSaat.AddMinutes(r.SureDakika) &&
                                bitis > r.TarihSaat);

                            if (!cakismaVar)
                            {
                                bosSaatler.Add(suAn.ToString(@"hh\:mm"));
                            }
                        }

                        suAn = suAn.Add(TimeSpan.FromMinutes(30));
                    }
                }

                if (bosSaatler.Any())
                {
                    sonuc.Add(new UygunHekimSaatDto
                    {
                        VeterinerId = vet.Id,
                        VeterinerAdSoyad = vet.AdSoyad,
                        UzmanlikAlani = vet.UzmanlikAlani,
                        HizmetAdi = hizmet.Ad,
                        SureDakika = hizmet.SureDakika,
                        UygunSaatler = bosSaatler
                    });
                }
            }

            return sonuc;
        }

        public async Task<RandevuIslemSonucu> RandevuOlusturAsync(
            string kullaniciId,
            bool adminMi,
            int evcilHayvanId,
            int veterinerId,
            int hizmetId,
            DateTime tarihSaat)
        {
            if (tarihSaat <= DateTime.Now)
            {
                return new RandevuIslemSonucu { Basarili = false, Mesaj = "Geçmiş bir tarih veya saate randevu alınamaz." };
            }

            var hayvan = await _context.EvcilHayvanlar.FindAsync(evcilHayvanId);
            if (hayvan == null)
            {
                return new RandevuIslemSonucu { Basarili = false, Mesaj = "Seçilen evcil hayvan bulunamadı." };
            }

            if (!adminMi && hayvan.SahipId != kullaniciId)
            {
                return new RandevuIslemSonucu { Basarili = false, Mesaj = "Başka bir üyeye ait evcil hayvan için randevu oluşturamazsınız." };
            }

            var hizmet = await _context.Hizmetler.FindAsync(hizmetId);
            if (hizmet == null)
            {
                return new RandevuIslemSonucu { Basarili = false, Mesaj = "Seçilen hizmet bulunamadı." };
            }

            var veteriner = await _context.Veterinerler
                .Include(v => v.VeterinerHizmetler)
                .Include(v => v.Musaitlikler)
                .FirstOrDefaultAsync(v => v.Id == veterinerId);

            if (veteriner == null)
            {
                return new RandevuIslemSonucu { Basarili = false, Mesaj = "Seçilen veteriner hekim bulunamadı." };
            }

            if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            {
                return new RandevuIslemSonucu
                {
                    Basarili = false,
                    Mesaj = $"{veteriner.AdSoyad} seçilen '{hizmet.Ad}' hizmetini vermemektedir."
                };
            }

            var baslangicSaati = tarihSaat.TimeOfDay;
            var bitisSaati = baslangicSaati.Add(TimeSpan.FromMinutes(hizmet.SureDakika));

            var musaitMi = veteriner.Musaitlikler.Any(m =>
                m.Gun == tarihSaat.DayOfWeek &&
                m.BaslangicSaati <= baslangicSaati &&
                m.BitisSaati >= bitisSaati);

            if (!musaitMi)
            {
                return new RandevuIslemSonucu
                {
                    Basarili = false,
                    Mesaj = $"{veteriner.AdSoyad} seçilen gün ve saat aralığında ({baslangicSaati:hh\\:mm} - {bitisSaati:hh\\:mm}) müsait değildir."
                };
            }

            var yeniBaslangic = tarihSaat;
            var yeniBitis = tarihSaat.AddMinutes(hizmet.SureDakika);
            var gunBaslangici = tarihSaat.Date;
            var gunBitisi = gunBaslangici.AddDays(1);

            var ayniGunRandevular = await _context.Randevular
                .Where(r => r.VeterinerId == veterinerId &&
                            r.TarihSaat >= gunBaslangici &&
                            r.TarihSaat < gunBitisi &&
                            r.Durum != RandevuDurumu.Reddedildi &&
                            r.Durum != RandevuDurumu.IptalEdildi)
                .ToListAsync();

            var cakisanRandevu = ayniGunRandevular.FirstOrDefault(r =>
                yeniBaslangic < r.TarihSaat.AddMinutes(r.SureDakika) &&
                yeniBitis > r.TarihSaat);

            if (cakisanRandevu != null)
            {
                var cakisanBitis = cakisanRandevu.TarihSaat.AddMinutes(cakisanRandevu.SureDakika);
                return new RandevuIslemSonucu
                {
                    Basarili = false,
                    Mesaj = $"Seçilen saat çakışıyor: {veteriner.AdSoyad} için {cakisanRandevu.TarihSaat:HH:mm} - {cakisanBitis:HH:mm} arasında başka bir randevu bulunuyor."
                };
            }

            var hayvanRandevulari = await _context.Randevular
                .Where(r => r.EvcilHayvanId == evcilHayvanId &&
                            r.TarihSaat >= gunBaslangici &&
                            r.TarihSaat < gunBitisi &&
                            r.Durum != RandevuDurumu.Reddedildi &&
                            r.Durum != RandevuDurumu.IptalEdildi)
                .ToListAsync();

            var hayvanCakismasi = hayvanRandevulari.Any(r =>
                yeniBaslangic < r.TarihSaat.AddMinutes(r.SureDakika) &&
                yeniBitis > r.TarihSaat);

            if (hayvanCakismasi)
            {
                return new RandevuIslemSonucu
                {
                    Basarili = false,
                    Mesaj = $"{hayvan.Ad} için bu saat aralığında zaten bir randevu bulunuyor."
                };
            }

            var randevu = new Randevu
            {
                EvcilHayvanId = evcilHayvanId,
                VeterinerId = veterinerId,
                HizmetId = hizmetId,
                TarihSaat = tarihSaat,
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                Durum = RandevuDurumu.Bekliyor,
                OlusturmaTarihi = DateTime.Now
            };

            _context.Randevular.Add(randevu);
            await _context.SaveChangesAsync();

            return new RandevuIslemSonucu
            {
                Basarili = true,
                Mesaj = "Randevu talebiniz oluşturuldu (Bekliyor durumunda).",
                Randevu = randevu
            };
        }
    }
}
