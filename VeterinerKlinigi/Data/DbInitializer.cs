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

            await OrnekTestVerileriniEkleAsync(context, userManager);

            var anahtarsizKullanicilar = await context.Users
                .Where(u => string.IsNullOrEmpty(u.McpApiKey))
                .ToListAsync();

            if (anahtarsizKullanicilar.Any())
            {
                foreach (var u in anahtarsizKullanicilar)
                {
                    u.McpApiKey = Guid.NewGuid().ToString("N");
                }
                await context.SaveChangesAsync();
            }
        }

        private static async Task OrnekTestVerileriniEkleAsync(AppDbContext context, UserManager<ApplicationUser> userManager)
        {
            var ali = await KullaniciOlusturAsync(userManager, "ali.kaya@sakarya.edu.tr", "uye123", "Ali Kaya", "Uye");
            var elif = await KullaniciOlusturAsync(userManager, "elif.can@sakarya.edu.tr", "uye123", "Elif Can", "Uye");

            if (!await context.EvcilHayvanlar.AnyAsync(e => e.SahipId == ali.Id))
            {
                var karabas = new EvcilHayvan
                {
                    Ad = "Karabaş",
                    Tur = "Köpek",
                    Irk = "Golden Retriever",
                    DogumTarihi = new DateTime(2022, 3, 18),
                    Kilo = 28.5,
                    SahipId = ali.Id
                };

                var boncuk = new EvcilHayvan
                {
                    Ad = "Boncuk",
                    Tur = "Kedi",
                    Irk = "British Shorthair",
                    DogumTarihi = new DateTime(2024, 1, 9),
                    Kilo = 3.8,
                    SahipId = ali.Id
                };

                var limon = new EvcilHayvan
                {
                    Ad = "Limon",
                    Tur = "Kuş",
                    Irk = "Muhabbet Kuşu",
                    DogumTarihi = new DateTime(2024, 8, 22),
                    Kilo = 0.2,
                    SahipId = elif.Id
                };

                context.EvcilHayvanlar.AddRange(karabas, boncuk, limon);
                await context.SaveChangesAsync();

                context.AsiKayitlari.AddRange(
                    new AsiKaydi
                    {
                        EvcilHayvanId = karabas.Id,
                        AsiAdi = "Kuduz Aşısı",
                        YapildigiTarih = DateTime.Today.AddMonths(-11),
                        SonrakiDozTarihi = DateTime.Today.AddDays(18),
                        Notlar = "Yaklaşan yıllık doz."
                    },
                    new AsiKaydi
                    {
                        EvcilHayvanId = karabas.Id,
                        AsiAdi = "Karma Aşı",
                        YapildigiTarih = DateTime.Today.AddMonths(-13),
                        SonrakiDozTarihi = DateTime.Today.AddDays(-10),
                        Notlar = "Tekrar dozu gecikmiş."
                    },
                    new AsiKaydi
                    {
                        EvcilHayvanId = boncuk.Id,
                        AsiAdi = "İç-Dış Parazit",
                        YapildigiTarih = DateTime.Today.AddMonths(-2),
                        SonrakiDozTarihi = DateTime.Today.AddMonths(1),
                        Notlar = "Sorunsuz uygulandı."
                    }
                );

                await context.SaveChangesAsync();
            }

            if (!await context.Randevular.AnyAsync())
            {
                var vet1 = await context.Veterinerler.FirstOrDefaultAsync(v => v.Email == "ayse.yilmaz@patidostlari.com");
                var vet2 = await context.Veterinerler.FirstOrDefaultAsync(v => v.Email == "mehmet.kaya@patidostlari.com");
                var muayene = await context.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Genel Muayene");
                var karmaAsi = await context.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Karma Aşı");
                var disTemizligi = await context.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Diş Temizliği");
                var pamuk = await context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Ad == "Pamuk");
                var karabas = await context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Ad == "Karabaş");
                var boncuk = await context.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Ad == "Boncuk");

                if (vet1 != null && vet2 != null && muayene != null && karmaAsi != null && disTemizligi != null &&
                    pamuk != null && karabas != null && boncuk != null)
                {
                    var sonrakiIsGunu = DateTime.Today.AddDays(1);
                    while (sonrakiIsGunu.DayOfWeek == DayOfWeek.Saturday || sonrakiIsGunu.DayOfWeek == DayOfWeek.Sunday)
                    {
                        sonrakiIsGunu = sonrakiIsGunu.AddDays(1);
                    }

                    context.Randevular.AddRange(
                        new Randevu
                        {
                            EvcilHayvanId = pamuk.Id,
                            VeterinerId = vet1.Id,
                            HizmetId = muayene.Id,
                            TarihSaat = DateTime.Today.AddDays(-12).AddHours(10),
                            SureDakika = muayene.SureDakika,
                            Ucret = muayene.Ucret,
                            Durum = RandevuDurumu.Tamamlandi,
                            MuayeneNotu = "Genel sağlık durumu iyi, kilo kontrolü normal. 6 ay sonra tekrar kontrol önerildi."
                        },
                        new Randevu
                        {
                            EvcilHayvanId = karabas.Id,
                            VeterinerId = vet2.Id,
                            HizmetId = disTemizligi.Id,
                            TarihSaat = DateTime.Today.AddDays(-5).AddHours(14),
                            SureDakika = disTemizligi.SureDakika,
                            Ucret = disTemizligi.Ucret,
                            Durum = RandevuDurumu.Tamamlandi,
                            MuayeneNotu = "Diş taşı temizliği başarıyla tamamlandı. Haftada 2 kez fırçalama önerildi."
                        },
                        new Randevu
                        {
                            EvcilHayvanId = karabas.Id,
                            VeterinerId = vet1.Id,
                            HizmetId = karmaAsi.Id,
                            TarihSaat = sonrakiIsGunu.AddHours(10),
                            SureDakika = karmaAsi.SureDakika,
                            Ucret = karmaAsi.Ucret,
                            Durum = RandevuDurumu.Onaylandi
                        },
                        new Randevu
                        {
                            EvcilHayvanId = boncuk.Id,
                            VeterinerId = vet1.Id,
                            HizmetId = muayene.Id,
                            TarihSaat = sonrakiIsGunu.AddHours(11),
                            SureDakika = muayene.SureDakika,
                            Ucret = muayene.Ucret,
                            Durum = RandevuDurumu.Bekliyor
                        },
                        new Randevu
                        {
                            EvcilHayvanId = pamuk.Id,
                            VeterinerId = vet2.Id,
                            HizmetId = muayene.Id,
                            TarihSaat = sonrakiIsGunu.AddHours(13),
                            SureDakika = muayene.SureDakika,
                            Ucret = muayene.Ucret,
                            Durum = RandevuDurumu.Onaylandi
                        }
                    );

                    await context.SaveChangesAsync();
                }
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
