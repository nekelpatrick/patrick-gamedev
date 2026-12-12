using UnityEngine;

namespace Prototype
{
    public static class Theme
    {
        public const string LeaderName = "Comendador";
        public const string ArmyLabel = "Ordem";
        public const string EnemyName = "Enferrujado";
        public const string EnemiesLabel = "Enferrujados";
        public const string BruteName = "Bigorna";
        public const string NodeName = "Boca";
        public const string NodesLabel = "Bocas";
        public const string NodesClosedLabel = "fechadas";
        public const string PowerName = "Fogo grego";
        public const string PowerCooldownFormat = "Fogo grego em {0}s";
        public const string PowerReady = "Fogo grego pronto (Espaço)";
        public const string HudFormat = "Vida {0}/{1:0}    Nível {2}    XP {3}/{4}    Abatidos {5}    Tempo {6:00}:{7:00}";
        public const string Controls = "WASD ou setas para andar. Espaço lança o fogo grego. A ordem luta sozinha. Feche as bocas antes que a ferrugem tome o chão. F3 mostra o desempenho.";
        public const string StatsFormat = "Desempenho: {0:0} fps, {1:0.0} ms por quadro, {2} enferrujados em campo";
        public const string CorruptedGround = "Chão enferrujado. Quem cai aqui se levanta contra a ordem.";
        public const string GameOverFormat = "O comendador caiu aos {0:00}:{1:00}.\n{2} enferrujados abatidos, {3} bocas fechadas.\nR para recomeçar.";

        public static readonly Color GroundColor = new Color(0.12f, 0.12f, 0.1f);
        public static readonly Color DecorColor = new Color(0.17f, 0.17f, 0.14f);
        public static readonly Color LeaderColor = new Color(0.96f, 0.86f, 0.55f);
        public static readonly Color EnemyColor = new Color(0.72f, 0.33f, 0.13f);
        public static readonly Color BruteColor = new Color(0.42f, 0.2f, 0.1f);
        public static readonly Color NodeColor = new Color(1f, 0.5f, 0.15f);
        public static readonly Color NodeDimColor = new Color(0.45f, 0.12f, 0.04f);
        public static readonly Color CorruptionColor = new Color(0.24f, 0.1f, 0.05f, 0.7f);
        public static readonly Color BoltColor = new Color(0.85f, 0.85f, 0.8f);
        public static readonly Color AuraColor = new Color(1f, 0.85f, 0.4f, 0.12f);
        public static readonly Color BurstColor = new Color(1f, 0.92f, 0.6f, 0.55f);
        public static readonly Color SparkColor = new Color(1f, 0.84f, 0.38f);
        public static readonly Color RingColor = new Color(1f, 0.86f, 0.45f, 0.85f);
        public static readonly Color HurtColor = new Color(1f, 0.3f, 0.22f);
        public static readonly Color BigNumberColor = new Color(1f, 0.85f, 0.4f);

        public static readonly string LevelUpText =
            "Subiu de nível. Escolha um recruta:\n" +
            $"[1] {RecruitName(RecruitKind.Melee)}, {RecruitRole(RecruitKind.Melee)}\n" +
            $"[2] {RecruitName(RecruitKind.Ranged)}, {RecruitRole(RecruitKind.Ranged)}\n" +
            $"[3] {RecruitName(RecruitKind.Aura)}, {RecruitRole(RecruitKind.Aura)}";

        public static string RecruitName(RecruitKind kind)
        {
            switch (kind)
            {
                case RecruitKind.Melee:
                    return "Templário";
                case RecruitKind.Ranged:
                    return "Besteiro";
                default:
                    return "Capelão";
            }
        }

        public static string RecruitRole(RecruitKind kind)
        {
            switch (kind)
            {
                case RecruitKind.Melee:
                    return "corpo a corpo";
                case RecruitKind.Ranged:
                    return "besta, à distância";
                default:
                    return "cuida dos feridos ao redor";
            }
        }

        public static Color RecruitColor(RecruitKind kind)
        {
            switch (kind)
            {
                case RecruitKind.Melee:
                    return new Color(0.88f, 0.88f, 0.9f);
                case RecruitKind.Ranged:
                    return new Color(0.52f, 0.6f, 0.7f);
                default:
                    return new Color(0.9f, 0.74f, 0.32f);
            }
        }
    }
}
