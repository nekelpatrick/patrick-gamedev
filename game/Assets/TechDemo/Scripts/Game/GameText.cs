namespace TechDemo
{
    internal static class GameText
    {
        public const string Commander = "Comendador";
        public const string Wolf = "Lobo";
        public const string LevelFormat = "Nível {0}";
        public const string Kills = "Abatidos";
        public const string Combo = "golpes";
        public const string Allies = "Ordem";
        public const string Enemies = "Tomados";
        public const string Wave = "Onda";
        public const string CleanLandFormat = "Terra limpa {0}%";
        public const string HowlReady = "Uivo pronto";
        public const string HowlWaitFormat = "Uivo em {0} s";
        public const string ControlsDayKeys = "WASD anda    Espaço ou clique golpeia    Shift ou botão direito investe    N anoitece";
        public const string ControlsNightKeys = "WASD anda    Espaço ou clique rasga    Shift ou botão direito investe    Q uiva    N amanhece";
        public const string ControlsDayPad = "Analógico anda    A golpeia    B investe    Select anoitece";
        public const string ControlsNightPad = "Analógico anda    A rasga    B investe    Y uiva    Select amanhece";
        public const string ChoiceTitleFormat = "Nível {0}. Quem entra na ordem?";
        public const string ChoiceHint = "1, 2 ou 3, um clique, ou X, Y e B no controle";
        public const string Dusk = "Anoitece";
        public const string Dawn = "Amanhece";
        public const string Taken = "A terra foi tomada";
        public const string Daylight = "A luz do dia volta";
        public const string Survivors = "Sobreviventes saem dos escombros";
        public const string SurvivorFreed = "Estava vivo lá dentro. Vai para a casa da ordem.";
        public const string ThornsFall = "O espinheiro se desfaz";
        public const string ValleyClean = "O vale está limpo";
        public const string PluralCleansed = " estão limpos";
        public const string SingularCleansed = " está limpa";
        public const string CommanderFell = "O comendador caiu";
        public const string CommanderRose = "O comendador se levanta";
        public const string ArmyFull = "A ordem está completa. Os feridos se levantam";
        public const string WaveFundidores = "Fundidores na borda da boca";
        public const string WaveBigornas = "Bigornas sobem da boca";

        public static readonly string[] Objectives = { "Feche a boca dos Campos", "Feche a boca da Aldeia", "Feche a grande boca da Abadia" };
        public static readonly string[] RecruitNames = { "Templário", "Besteiro", "Capelão" };
        public static readonly string[] RecruitArrivals = { "Um templário chega", "Um besteiro chega", "Um capelão chega" };
        public static readonly string[] RecruitFallen = { "Caiu um templário", "Caiu um besteiro", "Caiu um capelão" };
        public static readonly string[] RecruitRoles =
        {
            "Escudo e espada. Segura a linha e derruba com o escudo.",
            "Besta pesada. Abate de longe, até catorze metros.",
            "Lanterna e ataduras. Cuida dos feridos ao redor."
        };
        public static readonly string[] ChoiceKeys = { "1", "2", "3" };

        private static readonly string[] CleansedBanners =
        {
            WorldLayout.RegionName(0) + PluralCleansed,
            WorldLayout.RegionName(1) + SingularCleansed,
            WorldLayout.RegionName(2) + SingularCleansed
        };

        public static string Cleansed(int region)
        {
            if (region < 0)
            {
                region = 0;
            }
            return CleansedBanners[region < CleansedBanners.Length ? region : CleansedBanners.Length - 1];
        }
    }
}
