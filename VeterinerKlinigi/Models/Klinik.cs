using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.Models
{
    public class Klinik
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Klinik adı boş bırakılamaz.")]
        [StringLength(120)]
        [Display(Name = "Klinik Adı")]
        public string Ad { get; set; } = string.Empty;

        [Required(ErrorMessage = "Adres bilgisi zorunludur.")]
        [StringLength(250)]
        [Display(Name = "Adres")]
        public string Adres { get; set; } = string.Empty;

        [Required(ErrorMessage = "Telefon numarası zorunludur.")]
        [StringLength(20)]
        [Display(Name = "Telefon")]
        public string Telefon { get; set; } = string.Empty;

        [Required(ErrorMessage = "Açılış saati seçiniz.")]
        [Display(Name = "Açılış Saati")]
        public TimeSpan AcilisSaati { get; set; } = new TimeSpan(9, 0, 0);

        [Required(ErrorMessage = "Kapanış saati seçiniz.")]
        [Display(Name = "Kapanış Saati")]
        public TimeSpan KapanisSaati { get; set; } = new TimeSpan(18, 0, 0);

        public ICollection<Hizmet> Hizmetler { get; set; } = new List<Hizmet>();
        public ICollection<Veteriner> Veterinerler { get; set; } = new List<Veteriner>();
    }
}
