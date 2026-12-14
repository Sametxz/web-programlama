using System.ComponentModel.DataAnnotations;

namespace VeterinerKlinigi.ViewModels
{
    public class RandevuOlusturViewModel
    {
        [Required(ErrorMessage = "Evcil hayvan seçiniz.")]
        [Display(Name = "Evcil Hayvan")]
        public int EvcilHayvanId { get; set; }

        [Required(ErrorMessage = "Hizmet seçiniz.")]
        [Display(Name = "Hizmet")]
        public int HizmetId { get; set; }

        [Required(ErrorMessage = "Veteriner hekim seçiniz.")]
        [Display(Name = "Veteriner Hekim")]
        public int VeterinerId { get; set; }

        [Required(ErrorMessage = "Tarih seçiniz.")]
        [DataType(DataType.Date)]
        [Display(Name = "Randevu Tarihi")]
        public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

        [Required(ErrorMessage = "Saat seçiniz.")]
        [Display(Name = "Randevu Saati")]
        public string Saat { get; set; } = "10:00";
    }
}
