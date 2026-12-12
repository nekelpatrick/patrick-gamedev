using System.Globalization;
using UnityEngine;

namespace Prototype
{
    public static class Theme
    {
        public const string LeaderName = "Comendador";
        public const string CarroccioName = "Carroccio";
        public const string ArmyLabel = "Ordem";
        public const string EnemyName = "Enferrujado";
        public const string EnemiesLabel = "Enferrujados";
        public const string BruteName = "Bigorna";
        public const string NodeName = "Boca";
        public const string NodesLabel = "Bocas";
        public const string NodesClosedLabel = "fechadas";
        public const string PowerName = "Fogo grego";
        public const string PowerCooldownFormat = "Fogo grego em {0}s";
        public const string PowerReady = "Fogo grego pronto (Espaço ou A)";
        public const string AtalaiaName = "Atalaia";
        public const string MarkerName = "Rumo";
        public const string MouthMarkerName = "Rumo da boca";
        public const string CarroccioMarkerName = "Rumo do Carroccio";
        public const string CampMarkerName = "Rumo do acampamento";
        public const string BodyName = "Corpo";
        public const string ArmyLightName = "Luz do exército";
        public const string LanternName = "Lanterna";
        public const string HudFormat = "Vida {0}/{1:0}    Nível {2}    XP {3}/{4}    Abatidos {5}    {6} {7}:{8:00}    Carroccio {9}/{10:0}";
        public const string Controls = "WASD, setas ou analógico andam. Espaço ou A lança o fogo grego. Passe perto das faíscas para recolhê-las. Fique junto da Atalaia para reacendê-la. F3 desempenho, F4 avança a hora, F5 pula para a noite.";
        public const string StatsFormat = "Desempenho: {0:0} fps, {1:0.0} ms por quadro, {2} enferrujados em campo";
        public const string CorruptedGround = "Chão enferrujado. Quem cai aqui se levanta contra a ordem.";
        public const string ObjectiveFormat = "Reacenda a Atalaia. Feche as bocas. Guarde o Carroccio. Antes das Vésperas.    {0}    Bocas abertas {1}, por vir {2}";
        public const string AtalaiaDark = "Atalaia apagada";
        public const string AtalaiaLit = "Atalaia acesa";
        public const string AtalaiaProgressFormat = "Atalaia {0}%";
        public const string RelitText = "A Atalaia arde.";
        public const string TakenFormat = "Um {0} foi tomado.";
        public const string DeliveredFormat = "Um {0} voltou.";
        public const string DeliveryFailed = "A libertação falhou.";
        public const string RegionClean = "A ferrugem se desfaz. A região está limpa.";
        public const string LevelUpFormat = "Nível {0}. Quem entra na ordem?";
        public const string CardsHint = "1, 2, 3 ou clique. Setas ou direcional escolhem, Enter ou A confirmam.";
        public const string WonFormat = "A região está limpa.\n{0} enferrujados abatidos, {1} bocas fechadas.\n{2} homens perdidos, {3} trazidos de volta.\n{4} mortos no campo, {5} na luz.\nOs do campo se levantam nas Matinas se ninguém os levar à luz.\n\nN ou Y para as Completas. R ou Start para recomeçar.";
        public const string LostFormat = "Vésperas. A ferrugem fica com a região.\n{0} enferrujados abatidos, {1} bocas fechadas.\n{2} homens perdidos, {3} trazidos de volta.\n{4} mortos no campo, {5} na luz.\nOs do campo se levantam nas Matinas se ninguém os levar à luz.\n\nN ou Y para as Completas. R ou Start para recomeçar.";
        public const string CarroccioFellFormat = "O Carroccio tombou {0}. O sino ficou na lama.\n{1} enferrujados abatidos, {2} bocas fechadas.\n\nR ou Start para recomeçar.";
        public const string CommanderFell = "O comendador caiu. Os homens o levam ao Carroccio.";
        public const string CommanderUp = "O comendador se levanta, ferido.";
        public const string CommanderDownFormat = "O comendador se levanta em {0}";
        public const string WolfName = "Lobo";
        public const string NightBanner = "Completas. Ninguém vê o comendador sair.";
        public const string NightControls = "WASD ou analógico andam. J, clique ou X golpeiam, e o terceiro golpe atordoa. L, botão direito ou Y lançam ao ar. U, botão do meio ou B uivam. Espaço, K ou A investem. F4 avança às Matinas.";
        public const string NightHudFormat = "Vida {0}/{1:0}    Investidas {2}/{3}    Matinas em {4}:{5:00}    Abatidos {6}";
        public const string ChainHowlReadyFormat = "Maior sequência {0}    Uivo pronto";
        public const string ChainHowlWaitFormat = "Maior sequência {0}    Uivo em {1} s";
        public const string ComboLabel = "golpes";
        public const string AirHitsFormat = "{0} no ar";
        public const string MatinasFormat = "Matinas. O lobo volta antes do sino.\n{0}\nMaior sequência: {1} golpes.\nDano sofrido: {2}.\n\nR ou Start para um novo dia.";
        public const string WolfFellFormat = "O lobo caiu antes das Matinas. O comendador acorda na lama, longe do acampamento.\n{0}\nMaior sequência: {1} golpes.\nDano sofrido: {2}.\n\nR ou Start para um novo dia.";
        public const string RisenNone = "Nenhum morto se levantou no campo.";
        public const string RisenOne = "Um morto se levantou no campo.";
        public const string RisenFormat = "{0} mortos se levantaram no campo.";
        private const string CardBodyFormat = "{0}\n\nVida {1:0.#}\n{2} {3:0.#} por segundo\n{4} {5:0.#}\n\nNa ordem: {6}";

        public static readonly string[] HourNames = { "Laudes", "Prima", "Terça", "Sexta", "Noa", "Vésperas" };
        public static readonly string[] HourPhrases = { "nas Laudes", "na Prima", "na Terça", "na Sexta", "na Noa", "nas Vésperas" };
        public static readonly string[] HourBanners =
        {
            "Laudes. A Atalaia está apagada.",
            "Prima. Quatro sinos até as Vésperas.",
            "Terça. As bocas se abrem.",
            "Sexta. A luz no alto. O fogo grego queima mais longe.",
            "Noa. A ferrugem ganha força.",
            "Vésperas.",
        };
        public static readonly string[] CardKeys = { "1", "2", "3" };

        public static readonly Color GroundColor = new Color(0.12f, 0.12f, 0.1f);
        public static readonly Color DecorColor = new Color(0.17f, 0.17f, 0.14f);
        public static readonly Color LeaderColor = new Color(0.96f, 0.86f, 0.55f);
        public static readonly Color OutlineColor = new Color(0.07f, 0.06f, 0.05f);
        public static readonly Color CrossColor = new Color(0.72f, 0.09f, 0.07f);
        public static readonly Color LeaderDownColor = new Color(0.46f, 0.41f, 0.29f);
        public static readonly Color CarroccioColor = new Color(0.36f, 0.25f, 0.16f);
        public static readonly Color MastColor = new Color(0.22f, 0.15f, 0.09f);
        public static readonly Color BannerColor = new Color(0.86f, 0.81f, 0.7f);
        public static readonly Color BellColor = new Color(0.66f, 0.47f, 0.2f);
        public static readonly Color EnemyColor = new Color(0.72f, 0.33f, 0.13f);
        public static readonly Color BruteColor = new Color(0.42f, 0.2f, 0.1f);
        public static readonly Color NodeColor = new Color(1f, 0.5f, 0.15f);
        public static readonly Color NodeDimColor = new Color(0.45f, 0.12f, 0.04f);
        public static readonly Color CorruptionColor = new Color(0.24f, 0.1f, 0.05f, 0.7f);
        public static readonly Color BoltColor = new Color(0.85f, 0.85f, 0.8f);
        public static readonly Color AuraColor = new Color(1f, 0.85f, 0.4f, 0.3f);
        public static readonly Color BurstColor = new Color(1f, 0.92f, 0.6f, 0.55f);
        public static readonly Color SparkColor = new Color(1f, 0.84f, 0.38f);
        public static readonly Color RingColor = new Color(1f, 0.86f, 0.45f, 0.85f);
        public static readonly Color HurtColor = new Color(1f, 0.3f, 0.22f);
        public static readonly Color BigNumberColor = new Color(1f, 0.85f, 0.4f);
        public static readonly Color StoneColor = new Color(0.42f, 0.4f, 0.36f);
        public static readonly Color FlameDarkColor = new Color(0.3f, 0.1f, 0.04f);
        public static readonly Color FlameLitColor = new Color(1f, 0.78f, 0.32f);
        public static readonly Color RangeColor = new Color(1f, 0.9f, 0.6f, 0.18f);
        public static readonly Color LightColor = new Color(1f, 0.86f, 0.5f, 0.09f);
        public static readonly Color ArmyLightColor = new Color(1f, 0.86f, 0.5f, 0.06f);
        public static readonly Color LanternColor = new Color(1f, 0.85f, 0.45f);
        public static readonly Color EmberBodyColor = new Color(0.09f, 0.07f, 0.06f);
        public static readonly Color EmberEyeColor = new Color(1f, 0.5f, 0.16f);
        public static readonly Color GrassColor = new Color(0.1f, 0.15f, 0.08f);
        public static readonly Color MarkerColor = new Color(1f, 0.86f, 0.45f, 0.9f);
        public static readonly Color DimColor = new Color(0f, 0f, 0f, 0.55f);
        public static readonly Color CardColor = new Color(0.1f, 0.09f, 0.08f, 0.95f);
        public static readonly Color CardEdgeColor = new Color(0.3f, 0.26f, 0.2f);
        public static readonly Color CardFocusColor = new Color(1f, 0.82f, 0.38f);
        public static readonly Color CardKeyColor = new Color(0.75f, 0.7f, 0.6f);
        public static readonly Color XpBackColor = new Color(0f, 0f, 0f, 0.6f);
        public static readonly Color XpFillColor = new Color(1f, 0.78f, 0.3f);
        public static readonly Color HealthBackColor = new Color(0.1f, 0.04f, 0.03f, 0.85f);
        public static readonly Color HealthFillColor = new Color(0.78f, 0.16f, 0.1f);
        public static readonly Color NightGroundColor = new Color(0.05f, 0.05f, 0.045f);
        public static readonly Color NightDecorColor = new Color(0.09f, 0.09f, 0.08f);
        public static readonly Color WolfColor = new Color(0.22f, 0.2f, 0.19f);
        public static readonly Color WolfRimColor = new Color(0.55f, 0.5f, 0.45f);
        public static readonly Color WolfMuzzleColor = new Color(0.86f, 0.81f, 0.7f);
        public static readonly Color ShadowColor = new Color(0f, 0f, 0f, 0.4f);
        public static readonly Color SlashColor = new Color(0.88f, 0.86f, 0.8f, 0.85f);
        public static readonly Color FinisherColor = new Color(1f, 0.98f, 0.94f, 0.95f);
        public static readonly Color StaggerColor = new Color(0.55f, 0.53f, 0.5f);
        public static readonly Color BoneColor = new Color(0.9f, 0.87f, 0.8f);
        public static readonly Color HowlColor = new Color(0.86f, 0.81f, 0.7f, 0.75f);
        public static readonly Color MouthBurstColor = new Color(1f, 0.5f, 0.16f, 0.8f);
        public static readonly Color CampLightColor = new Color(1f, 0.86f, 0.5f, 0.08f);

        private static readonly NumberFormatInfo Decimals = new NumberFormatInfo { NumberDecimalSeparator = "," };

        public static string RisenLine(int count)
        {
            if (count <= 0)
            {
                return RisenNone;
            }
            return count == 1 ? RisenOne : string.Format(RisenFormat, count);
        }

        public static string RecruitName(RecruitKind kind)
        {
            switch (kind)
            {
                case RecruitKind.Melee:
                    return "Templário";
                case RecruitKind.Ranged:
                    return "Besteiro";
                case RecruitKind.Lantern:
                    return "Paladino";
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
                    return "besta, só no que a luz alcança";
                case RecruitKind.Lantern:
                    return "maça, golpe em área; a lanterna alarga a luz";
                default:
                    return "cuida dos feridos ao redor";
            }
        }

        public static string CardBody(RecruitKind kind, int inOrder)
        {
            var stats = RecruitStats.For(kind);
            var heals = kind == RecruitKind.Aura;
            var area = kind == RecruitKind.Lantern;
            return string.Format(Decimals, CardBodyFormat, RecruitRole(kind), stats.MaxHealth, heals ? "Cura" : "Dano", stats.PerSecond, heals ? "Raio" : area ? "Área" : "Alcance", area ? stats.Area : stats.Range, inOrder);
        }

        public static Color RecruitColor(RecruitKind kind)
        {
            switch (kind)
            {
                case RecruitKind.Melee:
                    return new Color(0.88f, 0.88f, 0.9f);
                case RecruitKind.Ranged:
                    return new Color(0.52f, 0.6f, 0.7f);
                case RecruitKind.Lantern:
                    return new Color(0.42f, 0.43f, 0.47f);
                default:
                    return new Color(0.9f, 0.74f, 0.32f);
            }
        }

        public static Color BodyColor(RecruitKind kind)
        {
            return Color.Lerp(RecruitColor(kind), GroundColor, 0.55f);
        }
    }
}
