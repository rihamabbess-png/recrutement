namespace Recrutement.ML;

// Une ligne du jeu de données nettoyée.
// Gender, Age et Location sont gardés pour les statistiques descriptives seulement.
// Ils ne doivent jamais être utilisés comme entrées des modèles.
public record CandidateRecord(
    string Gender,
    float Age,
    string EducationLevel,
    float ExperienceYears,
    float SkillScore,
    float AptitudeTestScore,
    float TechnicalTestScore,
    float CommunicationScore,
    float CertificationsCount,
    float PreviousCompanies,
    float InterviewScore,
    string Location,
    string JobRole,
    float ExpectedSalary,
    bool HiringDecision);