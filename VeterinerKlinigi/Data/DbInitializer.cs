using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.Data
{
    public static class DbInitializer
    {
        public static async Task SeedAsync(IServiceProvider serviceProvider)
        {
            var context = serviceProvider.GetRequiredService<AppDbContext>();
            var userManager = serviceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();

            await context.Database.MigrateAsync();

            string[] roller = { "Admin", "Veteriner", "Uye" };
            foreach (var rol in roller)
            {
                if (!await roleManager.RoleExistsAsync(rol))
                {
                    await roleManager.CreateAsync(new IdentityRole(rol));
                }
            }

            var adminEmail = "b231200023@sakarya.edu.tr";
            var admin = await userManager.FindByEmailAsync(adminEmail);
            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    AdSoyad = "Abdulsamet Özkan",
                    EmailConfirmed = true
                };
                var sonuc = await userManager.CreateAsync(admin, "sau");
                if (sonuc.Succeeded)
                {
                    await userManager.AddToRoleAsync(admin, "Admin");
                }
            }

            if (!await context.Klinikler.AnyAsync())
            {
                var klinik = new Klinik
                {
                    Ad = "Pati Dostları Veteriner Kliniği",
                    Adres = "Kemalpaşa Mah. Üniversite Cad. No:14 Serdivan / Sakarya",
                    Telefon = "0264 555 12 34",
                    AcilisSaati = new TimeSpan(9, 0, 0),
                    KapanisSaati = new TimeSpan(18, 0, 0)
                };
                context.Klinikler.Add(klinik);
                await context.SaveChangesAsync();

                var hizmetler = new List<Hizmet>
                {
                    new Hizmet { Ad = "Genel Muayene", Aciklama = "Detaylı fiziksel kontrol ve sağlık değerlendirmesi", SureDakika = 30, Ucret = 600, KlinikId = klinik.Id },
                    new Hizmet { Ad = "Karma Aşı", Aciklama = "Kedi ve köpekler için yıllık karma aşı uygulaması", SureDakika = 20, Ucret = 850, KlinikId = klinik.Id },
                    new Hizmet { Ad = "Kuduz Aşısı", Aciklama = "Yıllık zorunlu kuduz aşısı uygulaması", SureDakika = 20, Ucret = 500, KlinikId = klinik.Id },
                    new Hizmet { Ad = "Diş Temizliği", Aciklama = "Ultrasonik diş taşı temizliği ve ağız bakımı", SureDakika = 45, Ucret = 1400, KlinikId = klinik.Id },
                    new Hizmet { Ad = "Kısırlaştırma", Aciklama = "Cerrahi kısırlaştırma operasyonu ve kontrol", SureDakika = 90, Ucret = 3500, KlinikId = klinik.Id },
                    new Hizmet { Ad = "Tıraş ve Bakım", Aciklama = "Tüy tıraşı, banyo ve tırnak kesimi", SureDakika = 60, Ucret = 950, KlinikId = klinik.Id }
                };
                context.Hizmetler.AddRange(hizmetler);
                await context.SaveChangesAsync();

                var vet1User = await KullaniciOlusturAsync(userManager, "ayse.yilmaz@patidostlari.com", "vet123", "Dr. Ayşe Yılmaz", "Veteriner");
                var vet2User = await KullaniciOlusturAsync(userManager, "mehmet.kaya@patidostlari.com", "vet123", "Dr. Mehmet Kaya", "Veteriner");

                var vet1 = new Veteriner
                {
                    AdSoyad = "Dr. Ayşe Yılmaz",
                    UzmanlikAlani = "Küçük Hayvan ve İç Hastalıkları",
                    Telefon = "0532 111 22 33",
                    Email = vet1User.Email,
                    KlinikId = klinik.Id,
                    KullaniciId = vet1User.Id
                };

                var vet2 = new Veteriner
                {
                    AdSoyad = "Dr. Mehmet Kaya",
                    UzmanlikAlani = "Cerrahi ve Diş Hekimliği",
                    Telefon = "0533 444 55 66",
                    Email = vet2User.Email,
                    KlinikId = klinik.Id,
                    KullaniciId = vet2User.Id
                };

                context.Veterinerler.AddRange(vet1, vet2);
                await context.SaveChangesAsync();

                context.VeterinerHizmetler.AddRange(
                    new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetler[0].Id },
                    new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetler[1].Id },
                    new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetler[2].Id },
                    new VeterinerHizmet { VeterinerId = vet1.Id, HizmetId = hizmetler[5].Id },
                    new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = hizmetler[0].Id },
                    new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = hizmetler[3].Id },
                    new VeterinerHizmet { VeterinerId = vet2.Id, HizmetId = hizmetler[4].Id }
                );

                DayOfWeek[] haftaIci =
                {
                    DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday
                };

                foreach (var gun in haftaIci)
                {
                    context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                    {
                        VeterinerId = vet1.Id,
                        Gun = gun,
                        BaslangicSaati = new TimeSpan(9, 0, 0),
                        BitisSaati = new TimeSpan(17, 0, 0)
                    });
                    context.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                    {
                        VeterinerId = vet2.Id,
                        Gun = gun,
                        BaslangicSaati = new TimeSpan(10, 0, 0),
                        BitisSaati = new TimeSpan(18, 0, 0)
                    });
                }

                var ornekUye = await KullaniciOlusturAsync(userManager, "ornek.uye@sakarya.edu.tr", "uye123", "Zeynep Demir", "Uye");
                var pamuk = new EvcilHayvan
                {
                    Ad = "Pamuk",
                    Tur = "Kedi",
                    Irk = "Tekir",
                    DogumTarihi = new DateTime(2023, 5, 12),
                    Kilo = 4.2,
                    SahipId = ornekUye.Id
                };
                context.EvcilHayvanlar.Add(pamuk);
                await context.SaveChangesAsync();

                context.AsiKayitlari.AddRange(
                    new AsiKaydi
                    {
                        EvcilHayvanId = pamuk.Id,
                        AsiAdi = "Karma Aşı",
                        YapildigiTarih = DateTime.Today.AddMonths(-10),
                        SonrakiDozTarihi = DateTime.Today.AddMonths(2),
                        Notlar = "Sorunsuz uygulandı."
                    },
                    new AsiKaydi
                    {
                        EvcilHayvanId = pamuk.Id,
                        AsiAdi = "Kuduz Aşısı",
                        YapildigiTarih = DateTime.Today.AddMonths(-6),
                        SonrakiDozTarihi = DateTime.Today.AddMonths(6),
                        Notlar = "Yıllık tekrar gerekiyor."
                    }
                );

                await context.SaveChangesAsync();
            }
        }

        private static async Task<ApplicationUser> KullaniciOlusturAsync(
            UserManager<ApplicationUser> userManager,
            string email,
            string sifre,
            string adSoyad,
            string rol)
        {
            var kullanici = await userManager.FindByEmailAsync(email);
            if (kullanici != null)
            {
                return kullanici;
            }

            kullanici = new ApplicationUser
            {
                UserName = email,
                Email = email,
                AdSoyad = adSoyad,
                EmailConfirmed = true
            };

            var sonuc = await userManager.CreateAsync(kullanici, sifre);
            if (sonuc.Succeeded)
            {
                await userManager.AddToRoleAsync(kullanici, rol);
            }

            return kullanici;
        }
    }
}
