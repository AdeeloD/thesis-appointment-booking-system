namespace BookingSystem.API.Constants
{
    public static class ServiceCategories
    {
        public const string Beauty = "szepsegipar";
        public const string SpaWellness = "spa_wellness_masszazs";
        public const string HealthCare = "egeszsegugyi_rendeles";
        public const string Veterinary = "allatorvosi_kisallat";
        public const string Fitness = "fitnesz_edzes";
        public const string Court = "palya_teremfoglalas";
        public const string PhotoStudio = "fotostudio_kreativ";
        public const string TattooPiercing = "tetovalas_piercing";
        public const string Repair = "szerviz_javitas";
        public const string Education = "oktatas";
        public const string Other = "egyeb";

        public static readonly Dictionary<string, string> CategoryNames = new()
        {
            { Beauty, "Szépségipar" },
            { SpaWellness, "Spa, wellness, masszázs" },
            { HealthCare, "Egészségügyi rendelés" },
            { Veterinary, "Állatorvosi és kisállat-szolgáltatások" },
            { Fitness, "Fitnesz, személyi edzés, csoportos órák" },
            { Court, "Pálya, teremfoglalás" },
            { PhotoStudio, "Fotóstúdió, kreatív műterem" },
            { TattooPiercing, "Tetoválás, piercing" },
            { Repair, "Szerviz, javítás (autó, számítógép, telefon)" },
            { Education, "Oktatás" },
            { Other, "Egyéb" }
        };

        public static readonly string[] AllCategories =
        {
            Beauty,
            SpaWellness,
            HealthCare,
            Veterinary,
            Fitness,
            Court,
            PhotoStudio,
            TattooPiercing,
            Repair,
            Education,
            Other
        };

        public static bool IsValidCategory(string category)
        {
            return CategoryNames.ContainsKey(category);
        }

        public static string GetCategoryName(string category)
        {
            return CategoryNames.TryGetValue(category, out var name) ? name : category;
        }
    }
}
