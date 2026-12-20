using System.ComponentModel.DataAnnotations;

namespace Recrutement.ViewModels;

public class ApplyViewModel
{
    [Required(ErrorMessage = "Le nom complet est obligatoire.")]
    [Display(Name = "Nom complet")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le courriel est obligatoire.")]
    [EmailAddress(ErrorMessage = "Courriel invalide.")]
    [Display(Name = "Courriel")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Numéro de téléphone invalide.")]
    [Display(Name = "Téléphone")]
    public string? Phone { get; set; }

    [Required(ErrorMessage = "Le titre actuel est obligatoire.")]
    [Display(Name = "Titre actuel")]
    public string CurrentTitle { get; set; } = string.Empty;

    [Required(ErrorMessage = "Les années d'expérience sont obligatoires.")]
    [Range(0, 50, ErrorMessage = "Entrez un nombre entre 0 et 50.")]
    [Display(Name = "Années d'expérience")]
    public int YearsExperience { get; set; }

    [Required(ErrorMessage = "Le niveau d'études est obligatoire.")]
    [Display(Name = "Niveau d'études")]
    public string EducationLevel { get; set; } = string.Empty;

    [Required(ErrorMessage = "Le nombre de certifications est obligatoire.")]
    [Range(0, 20, ErrorMessage = "Entrez un nombre entre 0 et 20.")]
    [Display(Name = "Nombre de certifications")]
    public int CertificationsCount { get; set; }

    [Required(ErrorMessage = "Le nombre d'entreprises précédentes est obligatoire.")]
    [Range(0, 30, ErrorMessage = "Entrez un nombre entre 0 et 30.")]
    [Display(Name = "Nombre d'entreprises précédentes")]
    public int PreviousCompanies { get; set; }

    [Required(ErrorMessage = "Le salaire souhaité est obligatoire.")]
    [Range(0, 10000000, ErrorMessage = "Montant invalide.")]
    [Display(Name = "Salaire souhaité")]
    public decimal ExpectedSalary { get; set; }

    // Pas d'attribut Range ici : la validation est faite dans PublicController
    [Display(Name = "Consentement")]
    public bool Consent { get; set; }

    [Required(ErrorMessage = "Le CV en PDF est obligatoire.")]
    [Display(Name = "CV (PDF, 5 Mo max)")]
    public IFormFile? Cv { get; set; }
}