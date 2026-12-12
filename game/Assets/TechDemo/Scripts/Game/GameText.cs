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
        public const string Enemies = "Ferrugem";
        public const string Wave = "Onda";
        public const string Mouths = "Bocas";
        public const string MouthClosedFormat = "{0} s";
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
        public const string MouthClosed = "Uma boca se fecha.";
        public const string MouthReopened = "Uma boca se abre de novo.";
        public const string CommanderFell = "O comendador caiu.";
        public const string CommanderRose = "O comendador se levanta.";
        public const string ArmyFull = "A ordem está completa. Os feridos se levantam.";
        public const string WaveFundidores = "Fundidores na borda das bocas.";
        public const string WaveBigornas = "Bigornas sobem das bocas.";

        public static readonly string[] RecruitNames = { "Templário", "Besteiro", "Capelão" };
        public static readonly string[] RecruitArrivals = { "Um templário chega.", "Um besteiro chega.", "Um capelão chega." };
        public static readonly string[] RecruitFallen = { "Caiu um templário.", "Caiu um besteiro.", "Caiu um capelão." };
        public static readonly string[] RecruitRoles =
        {
            "Escudo e espada. Segura a linha e derruba com o escudo.",
            "Besta pesada. Abate de longe, até catorze metros.",
            "Lanterna e ataduras. Cuida dos feridos ao redor."
        };
        public static readonly string[] ChoiceKeys = { "1", "2", "3" };
    }
}
