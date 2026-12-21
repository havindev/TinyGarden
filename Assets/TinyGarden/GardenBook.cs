using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;

namespace TinyGarden
{
    public sealed partial class GardenScreen
    {
        enum BookTab { Orders, Collection, Map }
        BookTab bookTab;

        void OpenBook(BookTab tab)
        {
#if UNITY_IOS && !UNITY_EDITOR
            if (tab == BookTab.Map)
            {
                ShowNativeGardenMap();
                return;
            }
#endif
            bookTab = tab;
            RenderMenu(Page.Book);
        }

        void RenderBook()
        {
            string summary = bookTab switch
            {
                BookTab.Orders => "Deliver flowers from any of your gardens.",
                BookTab.Collection => $"{progress.DiscoveredCount} of {GardenProgress.Seeds.Length} varieties discovered",
                _ => "Drag to explore · pinch or scroll to zoom"
            };
            if (!ui.ShowBook((int)bookTab, summary, () => RenderMenu(Page.Home)))
                return;
            switch (bookTab)
            {
                case BookTab.Orders: RenderOrders(); break;
                case BookTab.Collection: RenderCollection(); break;
                default:
                    if (canvasLayout != null && canvasLayout.streetMap != null)
                        canvasLayout.streetMap.Show(progress.gardens, progress.garden.Count > 0 ? 1 : 0);
                    else
                        RenderGardenList();
                    break;
            }
            ui.FinishBook();
        }

        void RenderOrders()
        {
            progress.PrepareOrders();
            for (int slot = 0; slot < progress.orderRounds.Length; slot++)
            {
                int index = slot;
                var order = progress.Order(index);
                string flowers = order.first == order.second ? $"{order.quantity} × {GardenProgress.Seeds[order.first]}"
                    : $"{GardenProgress.Seeds[order.first]} + {GardenProgress.Seeds[order.second]}";
                string stock = order.first == order.second ? $"{progress.flowerStock[order.first]}/{order.quantity} collected"
                    : $"{progress.flowerStock[order.first]}/1 and {progress.flowerStock[order.second]}/1 collected";
                ui.BookEntry(flowers, $"{stock} · +{order.xp} XP", 0, order.first,
                    new GardenUi.ShopAction("Deliver", progress.CanDeliver(index), () =>
                    {
                        if (progress.Deliver(index))
                            PlayGardenSound("Harvest", 15);
                        OpenBook(BookTab.Orders);
                    }), coinReward: order.coins);
            }
        }

        void RenderCollection()
        {
            for (int i = 0; i < GardenProgress.CollectionTargets.Length; i++)
            {
                int index = i;
                int target = GardenProgress.CollectionTargets[i];
                bool claimed = progress.collectionRewards[i];
                ui.BookEntry($"{target} varieties", $"Reward: {GardenProgress.DecorNames[i]}", 1,
                    primary: new GardenUi.ShopAction(claimed ? "Claimed" : "Claim Reward",
                        !claimed && progress.DiscoveredCount >= target, () =>
                        {
                            if (progress.ClaimCollectionReward(index))
                                PlayGardenSound("Harvest", 15);
                            OpenBook(BookTab.Collection);
                        }));
            }
            for (int i = 0; i < GardenProgress.Seeds.Length; i++)
            {
                bool found = progress.discoveredFlowers[i];
                ui.BookEntry(GardenProgress.Seeds[i],
                    found ? $"{progress.flowerStock[i]} harvested flowers in stock" : "Harvest one to discover it.",
                    1, found ? i : -1);
            }
        }

        void RenderGardenList()
        {
            int localCount = progress.garden.Count > 0 ? 1 : 0;
            int total = progress.gardens.Count + localCount;
            int pinned = progress.gardens.FindAll(HasMapCoordinates).Count;
#if UNITY_IOS && !UNITY_EDITOR
            ui.BookEntry("Saved gardens", $"{total} total · {pinned} on the map", 2);
#else
            ui.BookEntry("Saved gardens", $"{total} saved", 2);
#endif
            if (total > pinned)
                ui.BookEntry("Location unavailable", $"{total - pinned} without a GPS fix", 2);
            if (total == 0)
                ui.BookEntry("No gardens yet", "Place your first pot in Play AR.", 2);
        }

        static bool HasMapCoordinates(SavedGarden garden) => garden.hasLocation &&
            Math.Abs(garden.latitude) <= 90 && Math.Abs(garden.longitude) <= 180;

#if UNITY_IOS && !UNITY_EDITOR
        [Serializable] sealed class NativeGardenMap
        {
            public int unpinned;
            public List<NativeGardenPin> pins = new();
        }

        [Serializable] sealed class NativeGardenPin
        {
            public double latitude;
            public double longitude;
            public float accuracy;
        }

        [DllImport("__Internal")] static extern void TinyGardenShowMap(string payload);

        void ShowNativeGardenMap()
        {
            var data = new NativeGardenMap { unpinned = progress.garden.Count > 0 ? 1 : 0 };
            for (int i = 0; i < progress.gardens.Count; i++)
            {
                var site = progress.gardens[i];
                if (HasMapCoordinates(site))
                    data.pins.Add(new NativeGardenPin
                    {
                        latitude = site.latitude, longitude = site.longitude, accuracy = site.LocationAccuracy
                    });
                else
                    data.unpinned++;
            }
            TinyGardenShowMap(JsonUtility.ToJson(data));
        }

#endif
    }
}
