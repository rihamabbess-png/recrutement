namespace Recrutement.ML;

public static class FeatureBuilder
{
    public static readonly string[] Roles =
    {
        "HR Executive", "Data Analyst", "ML Engineer", "Manager", "Software Engineer"
    };

    // Variables sans le salaire attendu (utilisées pour prédire le salaire)
    public const int BaseCount = 14;

    // Variables avec le salaire attendu (utilisées pour l'embauche, les groupes et le KNN)
    public const int FullCount = 15;

    public static float[] Base(CandidateRecord c)
    {
        var f = new float[BaseCount];
        f[0] = EducationRank(c.EducationLevel);
        f[1] = c.ExperienceYears;
        f[2] = c.SkillScore;
        f[3] = c.AptitudeTestScore;
        f[4] = c.TechnicalTestScore;
        f[5] = c.CommunicationScore;
        f[6] = c.CertificationsCount;
        f[7] = c.PreviousCompanies;
        f[8] = c.InterviewScore;

        int role = Array.IndexOf(Roles, c.JobRole);
        if (role >= 0) f[9 + role] = 1f;

        return f;
    }

    public static float[] Full(CandidateRecord c)
    {
        var f = new float[FullCount];
        Array.Copy(Base(c), f, BaseCount);
        f[BaseCount] = c.ExpectedSalary;
        return f;
    }

    private static float EducationRank(string e) => e switch
    {
        "High School" => 0f,
        "Diploma" => 1f,
        "Bachelors" => 2f,
        "Masters" => 3f,
        "PhD" => 4f,
        _ => 2f
    };
}