using System.ComponentModel.DataAnnotations;

namespace KampusKitap.ViewModels;

/// <summary>
/// HAFTA 12 — kayıt formu (Hafta 12 ders notu bölüm 4.2).
///
/// Buradaki kurallar FORMUN kurallarıdır (boş mu, e-posta biçiminde mi, iki parola aynı mı).
/// Parolanın ne kadar güçlü olacağına Identity karar verir: Program.cs'teki parola politikası.
/// Parola veritabanına hiçbir zaman bu hâliyle yazılmaz; UserManager onu özetleyip
/// (hash) AspNetUsers.PasswordHash sütununa yazar.
/// </summary>
public class KayitVM
{
    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi yazın.")]
    [Display(Name = "E-posta")]
    public string Eposta { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [DataType(DataType.Password)]
    [Display(Name = "Parola")]
    public string Parola { get; set; } = "";

    [Required(ErrorMessage = "{0} boş bırakılamaz.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Parola), ErrorMessage = "İki parola aynı değil.")]
    [Display(Name = "Parola (tekrar)")]
    public string ParolaTekrar { get; set; } = "";
}
