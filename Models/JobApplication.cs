using System.ComponentModel.DataAnnotations.Schema;

namespace Recrutement.Models;

public class JobApplication
{
    public int Id { get; set; }

    public int JobOfferId { get; set; }
    public JobOffer? JobOffer { get; set; }

    // Informations du candidat
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public string CurrentTitle { get; set; } = string.Empty;

    [Column(TypeName = "decimal(18,2)")]
    public decimal ExpectedSalary { get; set; }

    [Range(0, 50)]
    public int? YearsExperience { get; set; }

    // Profil pour l'analyse ML (saisi par le candidat)
    [MaxLength(30)]
    public string? EducationLevel { get; set; }

    [MaxLength(50)]
    public string? JobRole { get; set; }

    [Range(0, 20)]
    public int? CertificationsCount { get; set; }

    [Range(0, 30)]
    public int? PreviousCompanies { get; set; }

    // Évaluations RH (saisies par les recruteurs pendant le processus)
    [Range(0, 100)]
    public int? SkillScore { get; set; }

    [Range(0, 100)]
    public int? AptitudeTestScore { get; set; }

    [Range(0, 100)]
    public int? TechnicalTestScore { get; set; }

    [Range(0, 100)]
    public int? CommunicationScore { get; set; }

    [Range(0, 100)]
    public int? InterviewScore { get; set; }

    public string CvFilePath { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
    public ApplicationStatus Status { get; set; } = ApplicationStatus.EnAnalyse;

    // Résultats de l'évaluation IA
    public DateTime? AnalyzedAt { get; set; }
    public int? AiScore { get; set; }
    public bool? AiBudgetFit { get; set; }
    public string? AiCriteriaMet { get; set; }      // un par ligne
    public string? AiCriteriaMissing { get; set; }  // un par ligne
    public string? AiSummary { get; set; }
    public string? AiError { get; set; }

    // Suivi RH
    public string? HrNotes { get; set; }
    public string? ReviewedById { get; set; }
    public ApplicationUser? ReviewedBy { get; set; }
}