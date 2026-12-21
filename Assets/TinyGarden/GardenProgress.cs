using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyGarden
{
    [Serializable]
    internal sealed partial class GardenProgress
    {
        internal const string SaveKey = "TinyGarden.Progress.v1";
        internal static readonly string[] Pots = { "Terracotta", "Jade Glaze", "Honey Glaze", "Blue Porcelain", "Plum Glaze", "Daisy Clay", "Midnight Star", "Cloud Glaze", "Berry Sundae", "Moonstone" };
        internal static readonly string[] Seeds = { "Sunflower", "Pink Daisy", "Lavender", "Bluebell", "Cosmos", "Pansy", "Calendula", "Snowdrop", "Peony", "Moonflower" };
        internal static readonly int[] PotUnlock = { 1, 3, 5, 7, 9, 10, 12, 14, 17, 20 };
        internal static readonly int[] PotPrices = { 35, 100, 240, 360, 520, 630, 760, 950, 1250, 1650 };
        internal static readonly int[] SeedUnlock = { 1, 2, 4, 6, 8, 9, 11, 13, 16, 19 };
        internal static readonly int[] SeedPrices = { 0, 18, 34, 52, 72, 86, 105, 130, 158, 190 };

        internal const int FertilizerPrice = 10;
        internal const int BloomBoostPrice = 28;
        internal const int BloomBoostLevel = 5;

        public int coins = 80;
        public int fertilizerStock = 2;
        public int bloomBoostStock;
        public int xp;
        public int pot;
        public int seed;
        public int[] potLevels = StarterPotLevels();
        public int[] potStock;
        public int[] seedStock = new int[Seeds.Length];
        public List<SavedGardenPlot> garden = new();
        public string gardenMapAnchor;
        public Vector3 gardenMapPosition;
        public Quaternion gardenMapRotation = Quaternion.identity;
        public List<SavedGardenPlot> storedPlants = new();
        public List<SavedGarden> gardens = new();
        public int[] missionProgress = new int[GardenMission.Catalog.Length];
        public bool[] missionClaimed = new bool[GardenMission.Catalog.Length];

        internal void RecordMission(GardenMission.Goal goal)
        {
            int i = (int)goal;
            missionProgress[i] = Mathf.Min(missionProgress[i] + 1, GardenMission.Catalog[i].Target);
            RecordDaily(goal);
        }

        internal bool ClaimMission(int index)
        {
            var mission = GardenMission.Catalog[index];
            if (missionClaimed[index] || missionProgress[index] < mission.Target)
                return false;
            missionClaimed[index] = true;
            coins += mission.Coins;
            xp += mission.Xp;
            Save();
            return true;
        }

        internal int Level => 1 + xp / 30;
        internal int UpgradeCost(int index) => 25 + index * 15 + potLevels[index] * 15;
        internal const int MaxPotLevel = 5;
        internal int UpgradeLimit => Mathf.Min(Level, MaxPotLevel);
        internal bool PotUnlocked(int index) => Level >= PotUnlock[index];
        internal bool CanBuyPot(int index) => PotUnlocked(index) && coins >= PotPrices[index];
        internal bool CanUpgradePot(int index) => PotUnlocked(index) && potStock[index] > 0 &&
            potLevels[index] < UpgradeLimit && coins >= UpgradeCost(index);

        static int[] StarterPotLevels()
        {
            var levels = new int[Pots.Length];
            levels[0] = 1;
            return levels;
        }

        readonly bool transient;

        internal GardenProgress(bool transient = false) => this.transient = transient;

        internal static GardenProgress Load(bool transient = false)
        {
            var progress = new GardenProgress(transient);
            if (!transient && PlayerPrefs.HasKey(SaveKey))
            {
                try { JsonUtility.FromJsonOverwrite(PlayerPrefs.GetString(SaveKey), progress); }
                catch (ArgumentException) { progress = new GardenProgress(); }
            }

            int previousStockLength = progress.potStock?.Length ?? 0;
            Array.Resize(ref progress.potLevels, Pots.Length);
            Array.Resize(ref progress.potStock, Pots.Length);
            Array.Resize(ref progress.seedStock, Seeds.Length);
            for (int i = 0; i < Pots.Length; i++)
            {
                if (i >= previousStockLength && progress.potLevels[i] > 0)
                    progress.potStock[i] = 1;
                progress.potStock[i] = Mathf.Max(0, progress.potStock[i]);
                progress.potLevels[i] = progress.potStock[i] > 0
                    ? Mathf.Clamp(progress.potLevels[i], 1, MaxPotLevel) : 0;
            }
            progress.potStock[0] = Mathf.Max(1, progress.potStock[0]);
            for (int i = 0; i < Seeds.Length; i++)
                progress.seedStock[i] = Mathf.Max(0, progress.seedStock[i]);

            progress.garden ??= new List<SavedGardenPlot>();
            var reserved = new int[Pots.Length];
            progress.garden.RemoveAll(plot => plot == null || plot.pot < 0 || plot.pot >= Pots.Length ||
                ++reserved[plot.pot] > progress.potStock[plot.pot]);
            progress.gardens ??= new List<SavedGarden>();
            progress.gardens.RemoveAll(site => site == null);
            progress.NormalizeFeatures();
            foreach (var site in progress.gardens)
            {
                site.plots ??= new List<SavedGardenPlot>();
                site.plots.RemoveAll(plot => plot == null || plot.pot < 0 || plot.pot >= Pots.Length ||
                    ++reserved[plot.pot] > progress.potStock[plot.pot]);
                NormalizeDecorations(ref site.decorations);
            }
            var emptyGardens = progress.gardens.FindAll(site => site.plots.Count == 0);
            foreach (var site in emptyGardens)
            {
                progress.ReturnGardenDecorations(site.decorations);
                progress.gardens.Remove(site);
            }
            bool emptyPreview = progress.garden.Count == 0 && progress.previewDecorations.Count != 0;
            if (emptyPreview)
                progress.ReturnGardenDecorations(progress.previewDecorations);
            progress.storedPlants ??= new List<SavedGardenPlot>();
            progress.storedPlants.RemoveAll(plot => plot == null || plot.pot < 0 || plot.pot >= Pots.Length ||
                plot.stage == GardenPlot.Stage.Empty || ++reserved[plot.pot] > progress.potStock[plot.pot]);

            Array.Resize(ref progress.missionProgress, GardenMission.Catalog.Length);
            Array.Resize(ref progress.missionClaimed, GardenMission.Catalog.Length);
            for (int i = 0; i < GardenMission.Catalog.Length; i++)
                progress.missionProgress[i] = Mathf.Clamp(progress.missionProgress[i], 0, GardenMission.Catalog[i].Target);

            progress.coins = Mathf.Max(0, progress.coins);
            progress.fertilizerStock = Mathf.Max(0, progress.fertilizerStock);
            progress.bloomBoostStock = Mathf.Max(0, progress.bloomBoostStock);
            progress.xp = Mathf.Max(0, progress.xp);
            progress.potLevels[0] = Mathf.Max(1, progress.potLevels[0]);
            if (progress.pot < 0 || progress.pot >= Pots.Length || progress.potLevels[progress.pot] < 1)
                progress.pot = 0;
            if (progress.seed < 0 || progress.seed >= Seeds.Length || !progress.HasSeed(progress.seed))
                progress.seed = 0;
            if (emptyGardens.Count > 0 || emptyPreview)
                progress.Save();
#if UNITY_IOS && !UNITY_EDITOR
            foreach (var site in emptyGardens)
                if (!progress.gardens.Exists(remaining => remaining.id == site.id))
                    GardenTracking.DeleteMapFiles(site.id);
#endif
            return progress;
        }

        internal void ReturnGardenDecorations(List<SavedDecoration> decorations)
        {
            foreach (var decoration in decorations)
                decorStock[decoration.kind]++;
            decorations.Clear();
        }

        internal void Save()
        {
            if (transient)
                return;
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(this));
            PlayerPrefs.Save();
        }

        internal bool BuyPot(int index)
        {
            if (!CanBuyPot(index))
                return false;

            coins -= PotPrices[index];
            potLevels[index] = Mathf.Max(1, potLevels[index]);
            potStock[index]++;
            pot = index;
            Save();
            return true;
        }

        internal bool Upgrade(int index)
        {
            if (!CanUpgradePot(index))
                return false;

            coins -= UpgradeCost(index);
            potLevels[index]++;
            RecordMission(GardenMission.Goal.Upgrade);
            Save();
            return true;
        }

        internal bool BuyFertilizer()
        {
            if (coins < FertilizerPrice)
                return false;

            coins -= FertilizerPrice;
            fertilizerStock++;
            Save();
            return true;
        }

        internal bool BuyBloomBoost()
        {
            if (Level < BloomBoostLevel || coins < BloomBoostPrice)
                return false;
            coins -= BloomBoostPrice;
            bloomBoostStock++;
            Save();
            return true;
        }

        internal bool BuySeed(int index)
        {
            if (index == 0 || Level < SeedUnlock[index] || coins < SeedPrices[index])
                return false;

            coins -= SeedPrices[index];
            seedStock[index]++;
            seed = index;
            Save();
            return true;
        }

        internal bool HasSeed(int index) => index == 0 || seedStock[index] > 0;

        internal bool Sow(int index)
        {
            if (!HasSeed(index))
                return false;
            if (index > 0)
            {
                seedStock[index]--;
                if (!HasSeed(index))
                    seed = 0;
            }
            return true;
        }

        internal GardenHarvest Harvest(int potIndex, int seedIndex)
        {
            int previousLevel = Level;
            int rewardCoins = 30 + potIndex * 6 + (potLevels[potIndex] - 1) * 9 + seedIndex * 14;
            int rewardXp = 15 + seedIndex * 5;
            coins += rewardCoins;
            xp += rewardXp;
            RecordMission(GardenMission.Goal.Harvest);
            RecordFlower(seedIndex);
            Save();
            return new GardenHarvest(potIndex, seedIndex, rewardCoins, rewardXp, Level > previousLevel);
        }
    }

    [Serializable]
    internal sealed class SavedGarden
    {
        public string id;
        public string anchorId;
        public int markerId;
        public Vector3 markerPosition;
        public Quaternion markerRotation = Quaternion.identity;
        public string displayName;
        public List<SavedDecoration> decorations = new();
        public Vector3 offset;
        public Quaternion rotation = Quaternion.identity;
        public List<SavedGardenPlot> plots = new();
        public bool hasLocation;
        public double latitude;
        public double longitude;
        public float locationAccuracy;
        public long lastSeenUtcTicks;
        public long lastActivityUtcTicks;
        public int layoutRevision;
        public int mappedRevision;

        internal float LocationAccuracy => locationAccuracy > 0 ? locationAccuracy : 60f;
        internal double SearchDistance(LocationInfo location) =>
            DistanceTo(location) - location.horizontalAccuracy - LocationAccuracy;

        internal static int CompareForSearch(SavedGarden left, SavedGarden right, bool located, LocationInfo location)
        {
            if (located)
            {
                double leftDistance = left.hasLocation ? Math.Max(0, left.SearchDistance(location)) : 200;
                double rightDistance = right.hasLocation ? Math.Max(0, right.SearchDistance(location)) : 200;
                int priority = (leftDistance > 35).CompareTo(rightDistance > 35);
                if (priority != 0)
                    return priority;
                if (leftDistance > 35)
                    return leftDistance.CompareTo(rightDistance);
                int distanceBand = ((int)(leftDistance / 12)).CompareTo((int)(rightDistance / 12));
                if (distanceBand != 0)
                    return distanceBand;
            }

            int recentVisit = right.lastSeenUtcTicks.CompareTo(left.lastSeenUtcTicks);
            if (recentVisit != 0)
                return recentVisit;

            int recentCare = right.lastActivityUtcTicks.CompareTo(left.lastActivityUtcTicks);
            if (recentCare != 0)
                return recentCare;

            if (left.lastActivityUtcTicks == 0)
            {
                int unfinished = right.HasUnfinishedPlant.CompareTo(left.HasUnfinishedPlant);
                if (unfinished != 0)
                    return unfinished;
            }
            return 0;
        }

        bool HasUnfinishedPlant => plots.Exists(plot => plot.stage == GardenPlot.Stage.Water ||
            plot.stage == GardenPlot.Stage.Fertilizer || (plot.stage == GardenPlot.Stage.Growing &&
                plot.growUntilUtcTicks > DateTime.UtcNow.Ticks));

        internal static bool Contains(Vector3 origin, Vector3 point)
        {
            Vector3 delta = point - origin;
            // A floor, table and low shelf can share a garden. A separate story usually cannot.
            return Mathf.Abs(delta.y) <= 1.25f && delta.x * delta.x + delta.z * delta.z <= 4f;
        }

        internal double DistanceTo(LocationInfo location) => DistanceTo(location.latitude, location.longitude);

        internal double DistanceTo(double otherLatitude, double otherLongitude)
        {
            double north = (latitude - otherLatitude) * 111320;
            double east = (longitude - otherLongitude) * 111320 *
                Math.Cos((latitude + otherLatitude) * Math.PI / 360);
            return Math.Sqrt(north * north + east * east);
        }
    }

    [Serializable]
    internal sealed class SavedGardenPlot
    {
        public int pot;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
        public GardenPlot.Stage stage;
        public int seed;
        public int waters;
        public long growUntilUtcTicks;
        public float growthDuration;
    }

    internal sealed class GardenHarvest
    {
        internal readonly int Pot;
        internal readonly int Seed;
        internal readonly int Coins;
        internal readonly int Xp;
        internal readonly bool LevelUp;

        internal GardenHarvest(int pot, int seed, int coins, int xp, bool levelUp)
        {
            Pot = pot;
            Seed = seed;
            Coins = coins;
            Xp = xp;
            LevelUp = levelUp;
        }
    }
}
