namespace TechDemo
{
    internal static class GameText
    {
        public const string Commander = "Comendador";
        public const string Wolf = "Lobo";
        public const string LevelFormat = "Nível {0}";
        public const string Combo = "golpes";
        public const string Allies = "Ordem";
        public const string Enemies = "Tomados";
        public const string CleanLandFormat = "Terra limpa {0}%";
        public const string HowlWaitFormat = "Uivo em {0} s";
        public const string HowlKeys = "Q uiva";
        public const string HowlPad = "Y uiva";
        public const string FallsFormat = "Quedas {0} de {1}";
        public const string MetresFormat = "{0} m";
        public const string StatsFormat = "Vida {0}    Dano {1}    Alcance {2} m";
        public const string RestartKeys = "R recomeça";
        public const string RestartPad = "Menu recomeça";
        public const string RunLost = "O Comendador não levantou";
        public const string RunLostAlone = "Caiu sem um homem por perto para cobrir a queda.";
        public const string RunLostFallsFormat = "Caiu {0} vezes. Na última, ninguém o cobriu.";
        public const string EndMouths = "Bocas fechadas";
        public const string EndKills = "Abatidos";
        public const string EndMenLost = "Homens perdidos";
        public const string EndTime = "Tempo";
        public const string OfFormat = "{0} de {1}";
        public const string ClockFormat = "{0}:{1:00}";
        public const string ChoiceTitleFormat = "Nível {0}. Quem entra na ordem?";
        public const string ChoiceHint = "1, 2 ou 3, um clique, ou X, Y e B no controle";
        public const string Dusk = "Anoitece";
        public const string Dawn = "Amanhece";
        public const string Survivors = "Sobreviventes saem dos escombros";
        public const string SurvivorFreed = "Estava vivo lá dentro. Vai para a casa da ordem.";
        public const string ThornsFall = "O espinheiro se desfaz";
        public const string WallLesson = "Bata quando o cisto incha. Quieto, ele não sente o ferro.";
        public const string ValleyClean = "O vale está limpo";
        public const string PluralCleansed = " estão limpos";
        public const string SingularCleansed = " está limpa";
        public const string CommanderFell = "O Comendador caiu";
        public const string CommanderRose = "O Comendador se levanta";
        public const string ArmyFull = "A ordem está completa. Os feridos se levantam";
        public const string WaveFundidores = "Fundidores na borda da boca";
        public const string WaveBigornas = "Bigornas sobem da boca";
        public const string DodgeLesson = "Invista pela brasa. O golpe seguinte sai pesado.";
        public const string HeraldFundidor = "Um fundidor sobe da boca";
        public const string HeraldBigorna = "Uma bigorna sobe da boca";

        public static readonly string[] Objectives = { "Feche a boca dos Campos", "Feche a boca da Aldeia", "Feche a grande boca da Abadia" };
        public static readonly string[] WallObjectives = { "Rompa o cisto que fecha a Aldeia", "Rompa os dois cistos da Abadia" };
        public static readonly string[] WallBroken = { "O cisto estoura. A passagem abre.", "Os cistos estouram. A Abadia abre." };
        public static readonly string[] RecruitNames = { "Templário", "Besteiro", "Capelão" };
        public static readonly string[] RecruitArrivals = { "Um templário chega", "Um besteiro chega", "Um capelão chega" };
        public static readonly string[] RecruitFallen = { "Caiu um templário", "Caiu um besteiro", "Caiu um capelão" };
        public static readonly string[] RecruitRoles =
        {
            "Lança e escudo. Segura a linha e derruba quem encosta.",
            "Besta pesada. Abate de longe, até catorze metros.",
            "Ataduras e água. Cura os feridos num raio de cinco metros."
        };
        public static readonly string[] ChoiceKeys = { "1", "2", "3" };
        public static readonly string[] ChoicePadKeys = { "X", "Y", "B" };
        public static readonly string[] LessonKeys = { "Os Tomados saem da boca. Golpeie até ela fechar.", "WASD anda", "Espaço ou clique golpeia", "Shift ou botão direito investe" };
        public static readonly string[] LessonPad = { "Os Tomados saem da boca. Golpeie até ela fechar.", "Analógico esquerdo anda", "A golpeia", "B investe" };
        public static readonly string[] GainFormats = { "", "Seu golpe alcança {0} cm a mais", "Sua investida recarrega mais rápido", "Mais um golpe em cada sequência", "Sua vida máxima sobe {0}" };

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
