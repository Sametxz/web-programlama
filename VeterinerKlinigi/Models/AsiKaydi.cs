using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class AsiKaydi
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Aşı adı boş bırakılamaz.")]
        [StringLength(120)]
        [Display(Name = "Aşı Adı")]
        public string AsiAdi { get; set; } = string.Empty;

        [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
        [DataType(DataType.Date)]
        [Display(Name = "Yapıldığı Tarih")]
        public DateTime YapildigiTarih { get; set; } = DateTime.Today;

        [DataType(DataType.Date)]
        [Display(Name = "Bir Sonraki Doz Tarihi")]
        public DateTime? SonrakiDozTarihi { get; set; }

        [StringLength(300)]
        [Display(Name = "Notlar")]
        public string? Notlar { get; set; }

        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }
        public EvcilHayvan? EvcilHayvan { get; set; }
    }
}
