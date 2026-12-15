using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.DTOs
{
    public class VeterinerDto
    {
        public int Id { get; set; }
        public string AdSoyad { get; set; } = string.Empty;
        public string UzmanlikAlani { get; set; } = string.Empty;
        public string? Telefon { get; set; }
        public string? Email { get; set; }
        public string KlinikAdi { get; set; } = string.Empty;
        public List<string> Hizmetler { get; set; } = new();
    }

    public class HizmetCiroRaporDto
    {
        public int HizmetId { get; set; }
        public string HizmetAdi { get; set; } = string.Empty;
        public int ToplamRandevuSayisi { get; set; }
        public int OnayliVeyaTamamlananSayisi { get; set; }
        public decimal ToplamCiro { get; set; }
    }

    public class RandevuOlusturIstekDto
    {
        [Required]
        public int EvcilHayvanId { get; set; }

        [Required]
        public int VeterinerId { get; set; }

        [Required]
        public int HizmetId { get; set; }

        [Required]
        public DateTime TarihSaat { get; set; }
    }

    public class RandevuOzetDto
    {
        public int Id { get; set; }
        public int EvcilHayvanId { get; set; }
        public int VeterinerId { get; set; }
        public int HizmetId { get; set; }
        public string TarihSaat { get; set; } = string.Empty;
        public int SureDakika { get; set; }
        public decimal Ucret { get; set; }
        public string Durum { get; set; } = string.Empty;
    }
}
