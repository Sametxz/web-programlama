using VeterinerKlinigi.Models;

namespace VeterinerKlinigi.DTOs
{
    public class UygunHekimSaatDto
    {
        public int VeterinerId { get; set; }
        public string VeterinerAdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string HizmetAdi { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public List<string> UygunSaatler { get; set; } = new();
    }

    public class RandevuIslemSonucu
    {
        public bool Basarili { get; set; }
        public string Mesaj { get; set; } = string.Empty;
        public Randevu? Randevu { get; set; }
    }

    public class AsiKaydiDto
    {
        public int Id { get; set; }
        public string AsiAdi { get; set; } = string.Empty;
        public string YapildigiTarih { get; set; } = string.Empty;
        public string? SonrakiDozTarihi { get; set; }
        public string? Notlar { get; set; }
    }

    public class AsiTakvimiDto
    {
        public int EvcilHayvanId { get; set; }
        public string HayvanAdi { get; set; } = string.Empty;
        public string Tur { get; set; } = string.Empty;
        public List<AsiKaydiDto> GecmisAsilar { get; set; } = new();
        public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();
    }
}
