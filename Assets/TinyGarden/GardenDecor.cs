using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyGarden
{
    public sealed partial class GardenScreen
    {
        readonly List<PlacedDecoration> placedDecorations = new();

        sealed class PlacedDecoration
        {
            internal SavedDecoration Record;
            internal List<SavedDecoration> Records;
            internal Transform Model;
            internal BoxCollider HitBox;
        }

        void DecorCard(int index, int y, Transform parent)
        {
            int cost = GardenProgress.DecorPrices[index];
            var buy = new GardenUi.ShopAction("Buy", progress.coins >= cost, () =>
                CompleteShopAction(progress.BuyDecoration(index), "Purchase", 9), cost);
            ui.ShowShopItem(0, y, parent, GardenProgress.DecorNames[index],
                $"{progress.decorStock[index]} in bag", false, buy, decor: index);
        }

        void PlaceDecoration(int kind, Vector2 point)
        {
            if (tracker?.Ready != true || NeedsRestore || kind < 0 || progress.decorStock[kind] <= 0)
                return;
            var placement = tracker.Place(point);
            if (placement == null)
            {
                Announce("Aim at a clear surface beside a pot.");
                return;
            }

            Vector3 position = placement.position;
            Quaternion rotation = GardenPlot.FacingFrom(view, position);
            tracker.Release(placement);
#if UNITY_IOS && !UNITY_EDITOR
            SavedGarden site = null;
            Transform frame = null;
            float distance = float.PositiveInfinity;
            foreach (var pair in localGardens)
            {
                float range = (pair.Value.position - position).sqrMagnitude;
                if ((range >= distance && pair.Key != primaryGarden) ||
                    !SavedGarden.Contains(pair.Value.position, position) || !GardenTracking.IsTracked(pair.Value.parent))
                    continue;
                site = pair.Key;
                frame = pair.Value;
                distance = range;
                if (site == primaryGarden)
                    break;
            }
            if (site == null || site.plots.Count == 0 || !GardenTracking.HasMap(site))
            {
                Announce("Place decor beside a saved garden.");
                return;
            }
            var records = site.decorations;
#else
            var frame = gardenFrame;
            if (progress.garden.Count == 0 || frame == null || !GardenTracking.IsTracked(frame.parent) || !SavedGarden.Contains(frame.position, position))
            {
                Announce("Place a pot nearby before adding decor.");
                return;
            }
            var records = progress.previewDecorations;
#endif
            var record = new SavedDecoration
            {
                id = Guid.NewGuid().ToString("N"),
                kind = kind,
                position = frame.InverseTransformPoint(position),
                rotation = Quaternion.Inverse(frame.rotation) * rotation
            };
            records.Add(record);
            progress.decorStock[kind]--;
            progress.Save();
            SpawnDecoration(record, records, frame);
            PlayGardenSound("Popup", 4);
            Announce("Decoration placed.");
        }

        void RestoreDecorations(List<SavedDecoration> records, Transform frame)
        {
            foreach (var item in records)
                SpawnDecoration(item, records, frame);
        }

        void SpawnDecoration(SavedDecoration record, List<SavedDecoration> records, Transform frame)
        {
            var model = art.Set(GardenProgress.DecorNames[record.kind], frame);
            model.SetLocalPositionAndRotation(record.position, record.rotation);
            art.Decoration(model, record.kind);
            var hitBox = model.gameObject.AddComponent<BoxCollider>();
            hitBox.center = new Vector3(0, .085f, 0);
            hitBox.size = new Vector3(.19f, .17f, .17f);
            hitBox.isTrigger = true;
            placedDecorations.Add(new PlacedDecoration { Record = record, Records = records, Model = model, HitBox = hitBox });
        }

        void ReturnGardenDecorations(List<SavedDecoration> records)
        {
            placedDecorations.RemoveAll(item =>
            {
                if (item.Records != records)
                    return false;
                if (item.Model != null)
                {
                    item.Model.gameObject.SetActive(false);
                    Destroy(item.Model.gameObject);
                }
                return true;
            });
            progress.ReturnGardenDecorations(records);
        }

        bool DecorationOccupies(Vector3 point)
        {
            foreach (var decoration in placedDecorations)
            {
                if (decoration.Model == null || !GardenTracking.IsTracked(decoration.Model.parent.parent))
                    continue;
#if UNITY_IOS && !UNITY_EDITOR
                if (!IsInActiveGarden(decoration.Model))
                    continue;
#endif
                Vector3 delta = decoration.Model.position - point;
                if (Mathf.Abs(delta.y) < .12f && delta.x * delta.x + delta.z * delta.z < .2f * .2f)
                    return true;
            }
            return false;
        }

        void UpdateDecorations()
        {
            foreach (var decoration in placedDecorations)
            {
                if (decoration.Model == null)
                    continue;
                bool visible = tracker.Ready && GardenTracking.IsTracked(decoration.Model.parent.parent);
#if UNITY_IOS && !UNITY_EDITOR
                visible &= !tracker.Searching && IsInActiveGarden(decoration.Model);
#endif
                if (decoration.Model.gameObject.activeSelf != visible)
                    decoration.Model.gameObject.SetActive(visible);
            }
        }

        bool TryReturnDecoration(Vector2 point)
        {
            var ray = view.ScreenPointToRay(point);
            PlacedDecoration nearest = null;
            float distance = float.PositiveInfinity;
            foreach (var item in placedDecorations)
            {
                if (item.HitBox != null && item.HitBox.gameObject.activeInHierarchy &&
                    item.HitBox.Raycast(ray, out var hit, 8f) && hit.distance < distance)
                {
                    nearest = item;
                    distance = hit.distance;
                }
            }
            if (nearest == null)
                return false;

            nearest.Records.Remove(nearest.Record);
            progress.decorStock[nearest.Record.kind]++;
            placedDecorations.Remove(nearest);
            progress.Save();
            Destroy(nearest.Model.gameObject);
            PlayGardenSound("Popup", 4);
            Announce("Decoration returned to your bag.");
            return true;
        }
    }
}
