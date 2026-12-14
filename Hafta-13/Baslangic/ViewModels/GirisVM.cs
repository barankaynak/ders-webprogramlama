using System.ComponentModel.DataAnnotations;

namespace KampusKitap.ViewModels;

/// <summary>HAFTA 12 — giriş formu (Hafta 12 ders notu bölüm 4.3).</summary>
public class GirisVM
{
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yazın.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string Parola { get; set; } = "";

    // İşaretlenirse cookie KALICI olur (Expires taşır, tarayıcı kapanınca silinmez — Hafta 7).
    [Display(Name = "Beni hatırla")]
    public bool BeniHatirla { get; set; }
}
