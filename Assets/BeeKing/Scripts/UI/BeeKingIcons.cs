using UnityEngine;
using TMPro;
using BeeKing.Data;

namespace BeeKing.UI
{
    public sealed class BeeKingIcons : MonoBehaviour
    {
        public Sprite frameChitinPanel;
        public Sprite frameAmberCard;
        public Sprite frameGoldButton;
        public Sprite frameMossButton;
        public Sprite frameDangerBanner;
        public Sprite hexBadge;

        public Sprite iconNectar;
        public Sprite iconPollen;
        public Sprite iconWax;
        public Sprite iconMark;

        public Sprite iconQueen;
        public Sprite iconWorker;
        public Sprite iconScout;
        public Sprite iconGuard;
        public Sprite iconSpitter;
        public Sprite iconYoungQueen;

        public Sprite iconLua;
        public Sprite iconHoPhach;
        public Sprite iconMam;

        public Sprite iconCmdShield;
        public Sprite iconCmdRetreat;
        public Sprite iconCmdHold;
        public Sprite iconCmdReinforce;

        public Sprite iconHazardAnt;
        public Sprite iconHazardSpider;
        public Sprite iconHazardHornet;
        public Sprite iconHazardRival;
        public Sprite iconHazardBorer;
        public Sprite iconHazardBoss;
        public Sprite iconMiniBoss;

        public Sprite iconNavHive;
        public Sprite iconNavValley;
        public Sprite iconNavSquad;
        public Sprite iconNavMutation;
        public Sprite iconNavHome;
        public Sprite iconNavSettings;
        public Sprite iconQuest;
        public Sprite iconTier;
        public Sprite iconBattle;
        public Sprite iconRoyalJelly;
        public Sprite iconQuarters;
        public Sprite iconHealing;
        public Sprite iconAutoForage;

        public Sprite[] roomIcons = new Sprite[11];     // index = (int)RoomType
        public Sprite[] mutationIcons = new Sprite[10]; // index = (int)MutationId
        public Sprite[] blessingIcons = new Sprite[9];  // index = (int)BlessingId

        public TMP_FontAsset fontRegular;
        public TMP_FontAsset fontBold;

        public Sprite GetRoomIcon(RoomType r) =>
            roomIcons != null && (int)r >= 0 && (int)r < roomIcons.Length && roomIcons[(int)r] ? roomIcons[(int)r] : hexBadge;

        public Sprite GetMutationIcon(MutationId m) =>
            mutationIcons != null && (int)m >= 0 && (int)m < mutationIcons.Length && mutationIcons[(int)m] ? mutationIcons[(int)m] : iconMark;

        public Sprite GetBlessingIcon(BlessingId b) =>
            blessingIcons != null && (int)b >= 0 && (int)b < blessingIcons.Length && blessingIcons[(int)b] ? blessingIcons[(int)b] : iconPollen;

        public Sprite GetThreatIcon(ThreatType t) => t switch
        {
            ThreatType.AntRaider => iconHazardAnt,
            ThreatType.HiveLarvaRaider => iconHazardAnt,
            ThreatType.SpiderAmbusher => iconHazardSpider,
            ThreatType.HornetHunter => iconHazardHornet,
            ThreatType.RivalColony => iconHazardRival,
            ThreatType.WaxBorer => iconHazardBorer,
            ThreatType.HornetBoss => iconHazardBoss,
            ThreatType.OrchidMantisMiniBoss => iconMiniBoss ? iconMiniBoss : iconHazardSpider,
            ThreatType.StagBeetleMiniBoss => iconMiniBoss ? iconMiniBoss : iconHazardBorer,
            ThreatType.DragonflyMiniBoss => iconMiniBoss ? iconMiniBoss : iconHazardHornet,
            ThreatType.AntQueenBoss => iconHazardBoss ? iconHazardBoss : iconHazardAnt,
            ThreatType.SpiderQueenBoss => iconHazardBoss ? iconHazardBoss : iconHazardSpider,
            ThreatType.BeetleSoldier => iconHazardBorer ? iconHazardBorer : iconHazardAnt,
            ThreatType.MantisSoldier => iconMiniBoss ? iconMiniBoss : iconHazardSpider,
            ThreatType.EnemyStrongholdGarrison => iconHazardBoss,
            _ => iconHazardHornet
        };
    }
}
