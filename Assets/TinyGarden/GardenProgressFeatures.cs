using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyGarden
{
    internal sealed partial class GardenProgress
    {
        internal static readonly string[] DecorNames = { "Garden Sign", "Cat Statue", "Honey Lantern", "Mushroom Stool", "Songbird Bath" };
        internal static readonly int[] DecorPrices = { 45, 105, 150, 235, 380 };
        internal static readonly int[] CollectionTargets = { 3, 5, 7, Seeds.Length };

        public int[] flowerStock = new int[Seeds.Length];
        public bool[] discoveredFlowers = new bool[Seeds.Length];
        public int[] orderRounds = new int[3];
        public int[] orderPools = new int[3];
        public bool[] collectionRewards = new bool[CollectionTargets.Length];
        public int[] decorStock = new int[DecorNames.Length];
        public List<SavedDecoration> previewDecorations = new();

        internal int DiscoveredCount => Array.FindAll(discoveredFlowers, found => found).Length;

        void NormalizeFeatures()
        {
            Array.Resize(ref flowerStock, Seeds.Length);
            Array.Resize(ref discoveredFlowers, Seeds.Length);
            Array.Resize(ref orderRounds, 3);
            Array.Resize(ref orderPools, 3);
            Array.Resize(ref collectionRewards, CollectionTargets.Length);
            Array.Resize(ref decorStock, DecorNames.Length);
            for (int i = 0; i < Seeds.Length; i++)
            {
                flowerStock[i] = Mathf.Max(0, flowerStock[i]);
                discoveredFlowers[i] |= flowerStock[i] > 0;
            }
            for (int i = 0; i < orderRounds.Length; i++)
                orderRounds[i] = Mathf.Max(0, orderRounds[i]);
            for (int i = 0; i < decorStock.Length; i++)
                decorStock[i] = Mathf.Max(0, decorStock[i]);
            NormalizeDecorations(ref previewDecorations);
        }

        static void NormalizeDecorations(ref List<SavedDecoration> decorations)
        {
            decorations ??= new List<SavedDecoration>();
            decorations.RemoveAll(item => item == null || item.kind < 0 || item.kind >= DecorNames.Length);
        }

        void RecordFlower(int seedIndex)
        {
            flowerStock[seedIndex]++;
            discoveredFlowers[seedIndex] = true;
        }

        int UnlockedFlowerCount => Array.FindAll(SeedUnlock, level => level <= Level).Length;

        internal void PrepareOrders()
        {
            bool changed = false;
            for (int i = 0; i < orderPools.Length; i++)
            {
                if (orderPools[i] > 0 && orderPools[i] <= Seeds.Length)
                    continue;
                orderPools[i] = UnlockedFlowerCount;
                changed = true;
            }
            if (changed)
                Save();
        }

        internal (int first, int second, int quantity, int coins, int xp) Order(int slot)
        {
            int unlocked = orderPools[slot] > 0 ? orderPools[slot] : UnlockedFlowerCount;
            int round = orderRounds[slot] % Seeds.Length;
            int first = slot == 0 ? 0 : (round + slot - 1) % unlocked;
            int second = slot == 0 ? 0 : (first + slot) % unlocked;
            int quantity = first == second ? 2 + slot : 1;
            return (first, second, quantity, 45 + (first + second) * 13 + slot * 27, 12 + (first + second) * 3 + slot * 2);
        }

        internal bool CanDeliver(int slot)
        {
            var order = Order(slot);
            return flowerStock[order.first] >= order.quantity && flowerStock[order.second] > 0;
        }

        internal bool Deliver(int slot)
        {
            if (!CanDeliver(slot))
                return false;
            var order = Order(slot);
            flowerStock[order.first] -= order.quantity;
            if (order.first != order.second)
                flowerStock[order.second]--;
            coins += order.coins;
            xp += order.xp;
            orderRounds[slot] = (orderRounds[slot] % Seeds.Length) + 1;
            orderPools[slot] = UnlockedFlowerCount;
            RecordDailyDelivery();
            Save();
            return true;
        }

        internal bool ClaimCollectionReward(int index)
        {
            if (collectionRewards[index] || DiscoveredCount < CollectionTargets[index])
                return false;
            collectionRewards[index] = true;
            decorStock[index]++;
            xp += 20 + 10 * index;
            Save();
            return true;
        }

        internal bool BuyDecoration(int index)
        {
            if (coins < DecorPrices[index])
                return false;
            coins -= DecorPrices[index];
            decorStock[index]++;
            Save();
            return true;
        }
    }

    [Serializable]
    internal sealed class SavedDecoration
    {
        public string id;
        public int kind;
        public Vector3 position;
        public Quaternion rotation = Quaternion.identity;
    }
}
