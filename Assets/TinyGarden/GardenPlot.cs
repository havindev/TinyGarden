using System.Collections;
using UnityEngine;

namespace TinyGarden
{
    internal sealed class GardenPlot
    {
        internal enum Stage { Empty, Water, Fertilizer, Growing, Blooming, Ready }

        const float GrowthSeconds = 60;
        readonly GardenArt art;
        readonly Camera camera;
        readonly GardenGrowthBadge badge;
        readonly BoxCollider hitbox;
        Transform plant;
        long growUntilUtcTicks;
        float growthDuration = GrowthSeconds;
        double bloomUntil;
        int waters;

        internal int PotIndex { get; }
        internal int SeedIndex { get; private set; }
        internal Stage State { get; private set; }
        internal Transform Anchor { get; private set; }
        internal Transform Model { get; }
        internal bool WaitingForPlacement { get; set; }

        internal void ShowPlant(bool visible)
        {
            if (plant != null)
                plant.gameObject.SetActive(visible);
        }
        internal SavedGardenPlot Record { get; private set; }
        internal Transform HarvestFlower => State == Stage.Ready ? plant : null;

        internal GardenPlot(Transform anchor, int index, GardenArt art, GardenUi ui, Camera camera, Transform frame = null, SavedGardenPlot saved = null)
        {
            Anchor = anchor;
            PotIndex = index;
            this.art = art;
            this.camera = camera;
            Model = art.Pot(frame != null ? frame : anchor, index);
            if (saved == null)
                Model.rotation = FacingFrom(camera, anchor.position);
            else
                Model.SetLocalPositionAndRotation(saved.position, saved.rotation);

            hitbox = Model.gameObject.AddComponent<BoxCollider>();
            badge = new GardenGrowthBadge(ui, Model, camera);
            if (saved == null)
                SetState(Stage.Empty);
            else
                Restore(saved);
        }

        internal static Quaternion FacingFrom(Camera camera, Vector3 position)
        {
            Vector3 forward = Vector3.ProjectOnPlane(position - camera.transform.position, Vector3.up);
            return forward.sqrMagnitude > .001f ? Quaternion.LookRotation(forward, Vector3.up) :
                Quaternion.Euler(0, camera.transform.eulerAngles.y, 0);
        }

#if UNITY_IOS && !UNITY_EDITOR
        internal void AttachToGardenFrame(Transform frame)
        {
            Model.SetParent(frame, true);
            Anchor = frame.parent;
        }
#endif

        internal void RecordPlacement(Transform frame)
        {
            Record ??= new SavedGardenPlot { pot = PotIndex };
            Record.position = frame.InverseTransformPoint(Model.position);
            Record.rotation = Quaternion.Inverse(frame.rotation) * Model.rotation;
        }

        internal void Restore(SavedGardenPlot saved)
        {
            Record = saved;
            SeedIndex = Mathf.Clamp(saved.seed, 0, GardenProgress.Seeds.Length - 1);
            waters = Mathf.Clamp(saved.waters, 0, 3);
            growUntilUtcTicks = saved.growUntilUtcTicks;
            growthDuration = saved.growthDuration > 0 ? saved.growthDuration : GrowthSeconds;
            var state = saved.stage;
            if (state == Stage.Blooming || (state == Stage.Growing &&
                growUntilUtcTicks > 0 && growUntilUtcTicks <= System.DateTime.UtcNow.Ticks))
                state = Stage.Ready;
            if (state == Stage.Water)
                plant = art.Seed(Model);
            else if (state == Stage.Fertilizer || state == Stage.Growing)
                plant = art.Plant(Model, SeedIndex, false);
            else if (state == Stage.Ready)
            {
                state = Stage.Ready;
                plant = art.Plant(Model, SeedIndex, true);
            }
            SetState(state);
        }

        internal bool Raycast(Ray ray, out RaycastHit hit)
        {
            hit = default;
            return Model.gameObject.activeInHierarchy && hitbox.Raycast(ray, out hit, 20);
        }

        internal bool TryTap(Ray ray, Vector2 point, bool includeBadge, out float distance)
        {
            distance = float.PositiveInfinity;
            if (includeBadge && badge.Contains(point, camera))
            {
                distance = Vector3.Distance(ray.origin, Model.position);
                return true;
            }

            if (includeBadge && State == Stage.Ready && plant != null)
            {
                foreach (var part in plant.GetComponentsInChildren<Renderer>())
                    if (part.bounds.IntersectRay(ray, out float hitDistance) && hitDistance < distance)
                        distance = hitDistance;
                return distance < float.PositiveInfinity;
            }

            if (!Raycast(ray, out var hit))
                return false;
            distance = hit.distance;
            return true;
        }

        internal void Tick(bool tracked, double now)
        {
            if (Model == null)
                return;

            Model.gameObject.SetActive(tracked && !WaitingForPlacement);
            if (tracked && !WaitingForPlacement)
                badge.Face(camera);

            if (State == Stage.Growing)
            {
                float remaining = Mathf.Clamp((float)((growUntilUtcTicks - System.DateTime.UtcNow.Ticks) /
                    (double)System.TimeSpan.TicksPerSecond), 0, growthDuration);
                float amount = 1 - remaining / growthDuration;
                if (remaining > 0)
                {
                    badge.Draw(amount, remaining);
                    badge.SetHeight(Mathf.Lerp(.36f, .42f, amount));
                    plant.localScale = Vector3.one * Mathf.Lerp(1, 1.4f, amount);
                    return;
                }

                Object.Destroy(plant.gameObject);
                plant = art.Plant(Model, SeedIndex, true);
                plant.localScale = Vector3.one * .45f;
                bloomUntil = now + 1.25;
                SetState(Stage.Blooming);
            }

            if (State != Stage.Blooming)
                return;

            float fraction = Mathf.Clamp01(1 - (float)(bloomUntil - now) / 1.25f);
            float scale = Mathf.Lerp(.45f, 1, 1 - Mathf.Pow(1 - fraction, 3));
            plant.localScale = Vector3.one * scale;
            badge.SetHeight(Mathf.Max(.42f, .23f + scale * .34f));
            if (fraction >= 1)
                SetState(Stage.Ready);
        }

        internal bool Sow(int index)
        {
            if (State != Stage.Empty)
                return false;
            SeedIndex = index;
            waters = 0;
            plant = art.Seed(Model);
            SetState(Stage.Water);
            return true;
        }

        internal void Water()
        {
            if (State != Stage.Water)
                return;
            waters++;
            if (waters < 3)
            {
                SetState(Stage.Water);
                return;
            }

            Object.Destroy(plant.gameObject);
            plant = art.Plant(Model, SeedIndex, false);
            SetState(Stage.Fertilizer);
        }

        internal bool Fertilize(float durationMultiplier = 1)
        {
            if (State != Stage.Fertilizer)
                return false;
            growthDuration = GrowthSeconds * durationMultiplier;
            growUntilUtcTicks = System.DateTime.UtcNow.AddSeconds(growthDuration).Ticks;
            SetState(Stage.Growing);
            return true;
        }

        internal bool ClearBloom(out Transform harvestedPlant)
        {
            harvestedPlant = null;
            if (State != Stage.Ready)
                return false;
            harvestedPlant = plant;
            plant = null;
            waters = 0;
            growUntilUtcTicks = 0;
            SetState(Stage.Empty);
            return true;
        }

        void SetState(Stage state)
        {
            State = state;
            if (Record != null)
            {
                Record.stage = state;
                Record.seed = SeedIndex;
                Record.waters = waters;
                Record.growUntilUtcTicks = growUntilUtcTicks;
                Record.growthDuration = growthDuration;
            }
            float touchHeight = state == Stage.Ready ? .64f : .42f;
            hitbox.center = Vector3.up * (touchHeight / 2);
            hitbox.size = new Vector3(.20f, touchHeight, .20f);
            switch (state)
            {
                case Stage.Empty: badge.ShowPrompt("Drop a seed", .24f); break;
                case Stage.Water: badge.ShowPrompt($"Water {waters}/3", .27f, true); break;
                case Stage.Fertilizer: badge.ShowPrompt("Needs fertilizer", .35f); break;
                case Stage.Growing: badge.Draw(0, growthDuration); break;
                case Stage.Blooming: badge.ShowPrompt("Blooming", .43f); break;
                case Stage.Ready: badge.ShowPrompt("Tap to harvest", .57f); break;
            }
        }

        internal IEnumerator AnimateSeeds(Vector3? toolTip = null)
        {
            Vector3 source = toolTip.HasValue ? Model.InverseTransformPoint(toolTip.Value) : new Vector3(0, .38f, 0);
            var seeds = new Transform[7];
            for (int i = 0; i < seeds.Length; i++)
                seeds[i] = art.Seed(Model);

            for (float elapsed = 0; elapsed < .45f; elapsed += Time.unscaledDeltaTime)
            {
                if (Model == null)
                    yield break;
                float t = elapsed / .45f;
                for (int i = 0; i < seeds.Length; i++)
                {
                    float angle = i * 2.4f;
                    float radius = Mathf.Lerp(.079f, .027f, t);
                    seeds[i].localScale = new Vector3(.027f, .022f, .018f) * Mathf.Lerp(1.48f, .65f, t);
                    Vector3 destination = new Vector3(Mathf.Cos(angle) * radius, .155f, Mathf.Sin(angle) * radius);
                    seeds[i].localPosition = Vector3.Lerp(source + Vector3.up * (.008f * i), destination, t * t);
                    seeds[i].Rotate(210 * Time.unscaledDeltaTime, 0, 120 * Time.unscaledDeltaTime);
                }

                yield return null;
            }

            foreach (var seed in seeds)
                if (seed != null)
                    Object.Destroy(seed.gameObject);
        }
    }
}
