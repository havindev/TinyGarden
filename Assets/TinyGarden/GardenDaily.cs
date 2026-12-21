using System;
using UnityEngine;

namespace TinyGarden
{
    internal sealed partial class GardenProgress
    {
        internal static readonly string[] DailyNames = { "Fresh Starts", "Flower Basket", "Special Delivery" };
        internal static readonly string[] DailyDetails = { "Sow 2 seeds today.", "Harvest 2 flowers today.", "Deliver 1 order today." };
        internal static readonly int[] DailyTargets = { 2, 2, 1 };
        internal static readonly int[] DailyCoins = { 25, 45, 55 };
        public int dailyDay;
        public int[] dailyCounts = new int[DailyTargets.Length];
        public bool[] dailyClaimed = new bool[DailyTargets.Length];

        internal void AdvanceDaily()
        {
            int today = (int)(DateTime.UtcNow.Date.Ticks / TimeSpan.TicksPerDay);
            if (today <= dailyDay && dailyCounts?.Length == DailyTargets.Length && dailyClaimed?.Length == DailyTargets.Length)
                return;
            dailyDay = Mathf.Max(today, dailyDay);
            dailyCounts = new int[DailyTargets.Length];
            dailyClaimed = new bool[DailyTargets.Length];
        }

        void RecordDaily(GardenMission.Goal goal)
        {
            if (goal == GardenMission.Goal.Sow)
                RecordDailyAction(0);
            else if (goal == GardenMission.Goal.Harvest)
                RecordDailyAction(1);
        }

        void RecordDailyDelivery() => RecordDailyAction(2);

        void RecordDailyAction(int index)
        {
            AdvanceDaily();
            dailyCounts[index] = Mathf.Min(dailyCounts[index] + 1, DailyTargets[index]);
        }

        internal bool ClaimDaily(int index)
        {
            AdvanceDaily();
            if (dailyClaimed[index] || dailyCounts[index] < DailyTargets[index])
                return false;
            dailyClaimed[index] = true;
            coins += DailyCoins[index];
            xp += 12;
            Save();
            return true;
        }
    }
}
