using System;
using System.Collections;
using UnityEngine;

namespace TinyGarden
{
    internal sealed class GardenFarmer
    {
        internal enum ActionKind { Place, Sow, Water, Harvest, Return, Fertilize }

        const float ReachSeconds = .68f;
        const float RecoverSeconds = .48f;

        readonly GardenArt art;
        readonly Camera view;
        readonly Transform root;
        readonly Transform body;
        readonly Transform leftArm;
        readonly Transform rightArm;
        readonly Transform leftFoot;
        readonly Transform rightFoot;
        readonly Transform tail;
        readonly Transform hand;
        internal Vector3? ToolTip { get; private set; }

        internal GardenFarmer(GardenArt art, Camera view, Transform parent)
        {
            this.art = art;
            this.view = view;
            root = art.Set("Farmer cat", parent);
            body = art.Set("Farmer body", root);
            var orange = GardenArt.Hex(0xEE962F);
            var stripe = GardenArt.Hex(0xBF6429);
            var cream = GardenArt.Hex(0xFFEBC8);
            var blush = GardenArt.Hex(0xF37964);
            var sage = GardenArt.Hex(0x718D5E);
            var lightSage = GardenArt.Hex(0x9BB47E);
            var dark = GardenArt.Hex(0x392B23);
            var glass = GardenArt.Hex(0x153D40);
            Blob(body, "Cream shirt", new(0, .143f, 0), new(.126f, .135f, .091f), cream);
            art.Shape(PrimitiveType.Cube, body, "Sage overalls", new(0, .112f, .009f), new(.112f, .101f, .093f), sage);
            art.Shape(PrimitiveType.Cube, body, "Overall pocket", new(0, .115f, .057f), new(.05f, .035f, .011f), lightSage);
            for (int side = -1; side <= 1; side += 2)
            {
                art.Shape(PrimitiveType.Cube, body, "Overall strap", new(side * .035f, .165f, .04f),
                    new(.022f, .061f, .012f), sage);
                Blob(body, "Button", new(side * .035f, .149f, .051f), new(.015f, .015f, .008f), cream);
            }

            var head = art.Set("Oversized vinyl head", body);
            head.localPosition = new Vector3(0, .251f, .012f);
            Blob(head, "Vinyl head", Vector3.zero, new(.224f, .167f, .165f), orange);
            for (int side = -1; side <= 1; side += 2)
            {
                var ear = art.Set("Ear", head);
                ear.localPosition = new Vector3(side * .081f, .057f, -.005f);
                ear.localRotation = Quaternion.Euler(0, 0, -side * 23);
                Blob(ear, "Rounded ear", new(0, .024f, 0), new(.052f, .084f, .055f), orange);
                Blob(ear, "Inner ear", new(0, .025f, .022f), new(.029f, .055f, .014f), cream);
                Blob(head, "Cream muzzle", new(side * .024f, -.037f, .061f), new(.078f, .047f, .043f), cream);
                Blob(head, "Painted blush", new(side * .074f, -.032f, .056f), new(.026f, .025f, .012f), blush);
                Blob(head, "Eye surround", new(side * .044f, .003f, .074f), new(.043f, .047f, .017f), dark);
                Blob(head, "Glass eye", new(side * .044f, .003f, .082f), new(.036f, .040f, .016f), glass);
                Blob(head, "Eye highlight", new(side * .044f - .006f, .013f, .090f), new(.012f, .009f, .004f), cream);
                Blob(head, "Eye bounce", new(side * .044f + .009f, -.007f, .087f), new(.006f, .005f, .003f), lightSage);
                for (int line = 0; line < 2; line++)
                    Blob(head, "Painted tabby stripe", new(side * (.081f + line * .008f), .038f - line * .016f, .051f - line * .004f),
                        new(.030f, .009f, .010f), stripe).localRotation = Quaternion.Euler(0, side * 32, side * 28);
            }
            Blob(head, "Nose", new(0, -.022f, .084f), new(.021f, .013f, .009f), dark);
            art.MoldedCurve(head, "Smile", new(-.020f, -.035f, .083f), new(0, -.056f, .089f),
                new(.020f, -.035f, .083f), .005f, dark, 12);

            var cap = art.Set("Sage gardener cap", head);
            cap.localPosition = new Vector3(0, .072f, .001f);
            Blob(cap, "Cap crown", new(0, .014f, -.005f), new(.129f, .062f, .123f), sage);
            Blob(cap, "Cap brim", new(0, -.006f, .039f), new(.131f, .016f, .082f), lightSage)
                .localRotation = Quaternion.Euler(12, 0, 0);
            Blob(cap, "Cap button", new(0, .046f, -.007f), new(.019f, .009f, .019f), lightSage);

            leftArm = Limb("Left arm", new(-.057f, .168f, .013f), orange);
            rightArm = Limb("Right arm", new(.057f, .168f, .013f), orange);
            leftFoot = Foot("Left foot", -.036f, sage, dark);
            rightFoot = Foot("Right foot", .036f, sage, dark);
            tail = art.Set("Tail", body);
            tail.localPosition = new Vector3(0, .105f, -.043f);
            art.MoldedCurve(tail, "Molded tail", Vector3.zero, new(.09f, -.029f, -.093f),
                new(.098f, .079f, -.072f), .032f, orange, 20);
            hand = art.Set("Carried item", body);
            root.gameObject.SetActive(false);
        }

        Transform Blob(Transform parent, string name, Vector3 offset, Vector3 size, Color color) =>
            art.Shape(PrimitiveType.Sphere, parent, name, offset, size, color);

        Transform Limb(string name, Vector3 position, Color color)
        {
            var joint = art.Set(name, body);
            joint.localPosition = position;
            Blob(joint, "Sleeve", new(0, -.027f, 0), new(.044f, .079f, .037f), GardenArt.Hex(0xFFEBC8));
            Blob(joint, "Paw", new(0, -.060f, 0), new(.039f, .035f, .037f), color);
            return joint;
        }

        Transform Foot(string name, float x, Color fabric, Color boot)
        {
            var joint = art.Set(name, root);
            joint.localPosition = new Vector3(x, .074f, 0);
            Blob(joint, "Leg", new(0, -.025f, 0), new(.056f, .080f, .057f), fabric);
            art.Shape(PrimitiveType.Cube, joint, "Rounded boot", new(0, -.050f, .017f), new(.061f, .043f, .077f), boot);
            return joint;
        }

        Transform Prop(ActionKind action, int potIndex)
        {
            if (action == ActionKind.Place || action == ActionKind.Return)
                return art.Pot(hand, potIndex);
            if (action == ActionKind.Harvest)
                return null;

            if (action == ActionKind.Fertilize)
                return art.FertilizerModel(hand);

            var prop = art.Set(action == ActionKind.Water ? "Watering can" : "Seed packet", hand);
            if (action == ActionKind.Sow)
            {
                var paper = GardenArt.Hex(0xF4C58A);
                art.Shape(PrimitiveType.Cube, prop, "Packet", new(0, .042f, 0), new(.060f, .091f, .026f), paper);
                Blob(prop, "Packet label", new(0, .045f, -.015f), new(.036f, .046f, .004f), GardenArt.Hex(0x6E9969));
            }
            else
            {
                var sage = GardenArt.Hex(0x8BAA71);
                Blob(prop, "Can body", new(0, .045f, 0), new(.108f, .087f, .085f), sage);
                Blob(prop, "Can lid", new(0, .084f, 0), new(.060f, .017f, .052f), GardenArt.Hex(0xCBDDA8));
                Blob(prop, "Can spout", new(0, .061f, .063f), new(.024f, .025f, .095f), sage)
                    .localRotation = Quaternion.Euler(-27, 0, 0);
                Blob(prop, "Spout head", new(0, .081f, .104f), new(.034f, .021f, .028f), GardenArt.Hex(0xCBDDA8));
                art.MoldedCurve(prop, "Can handle", new(0, .07f, -.034f), new(0, .066f, -.121f),
                    new(0, .024f, -.035f), .015f, sage, 14);
            }
            return prop;
        }

        internal IEnumerator Perform(ActionKind action, Vector3 target, Quaternion targetRotation, int potIndex,
            Transform flower, Func<bool> visible, Action contact)
        {
            ToolTip = null;
            if (view == null || !visible())
            {
                contact();
                if (flower != null)
                    UnityEngine.Object.Destroy(flower.gameObject);
                yield break;
            }

            Vector3 forward = Vector3.ProjectOnPlane(view.transform.position - target, Vector3.up).normalized;
            if (forward.sqrMagnitude < .01f)
                forward = Vector3.back;
            Vector3 side = Vector3.Cross(Vector3.up, forward);
            Vector3 work = target + forward * .14f + side * .23f;
            Vector3 entry = OutsideView(work, side);
            Vector3 exit = OutsideView(work, action == ActionKind.Return ? forward : -side);
            Transform prop = Prop(action, potIndex);
            if (prop != null && action == ActionKind.Return)
                prop.gameObject.SetActive(false);
            root.position = entry;
            root.gameObject.SetActive(true);

            yield return Run(entry, work, visible, prop != null && action != ActionKind.Return);
            root.position = work;
            root.rotation = Quaternion.LookRotation(target - work, Vector3.up);
            Vector3 carry = new(0, .105f, .126f);
            Vector3 point = root.InverseTransformPoint(target);
            float height = action switch
            {
                ActionKind.Place or ActionKind.Return => 0,
                ActionKind.Harvest => .40f,
                _ => .23f
            };
            Vector3 reach = point + Vector3.up * height;
            if (action == ActionKind.Water)
                reach += new Vector3(0, .07f, -.095f);
            float tilt = action switch
            {
                ActionKind.Water => 47,
                ActionKind.Sow => 100,
                ActionKind.Fertilize => 118,
                _ => 0
            };
            for (float time = 0; time < ReachSeconds && visible(); time += Time.unscaledDeltaTime)
            {
                float t = Mathf.SmoothStep(0, 1, time / ReachSeconds);
                WorkPose(t, carry, reach, tilt);
                if (prop != null && action == ActionKind.Place)
                    prop.rotation = Quaternion.Slerp(root.rotation, targetRotation, t);
                yield return null;
            }

            WorkPose(1, carry, reach, tilt);
            if (action == ActionKind.Water)
                ToolTip = hand.TransformPoint(new Vector3(0, .081f, .104f));
            else if (action == ActionKind.Sow)
                ToolTip = hand.TransformPoint(new Vector3(0, .088f, 0));
            else if (action == ActionKind.Fertilize)
                ToolTip = hand.TransformPoint(new Vector3(0, .099f, 0));
            if (action == ActionKind.Place && prop != null)
                prop.gameObject.SetActive(false);
            contact();
            if (action == ActionKind.Return && prop != null)
                prop.gameObject.SetActive(true);
            if (action == ActionKind.Harvest && flower != null)
            {
                flower.SetParent(hand, false);
                flower.SetLocalPositionAndRotation(Vector3.zero, Quaternion.Euler(-22, 0, 13));
                flower.localScale = Vector3.one * .75f;
            }

            float pause = action switch
            {
                ActionKind.Water or ActionKind.Fertilize => .78f,
                ActionKind.Sow => .52f,
                _ => .26f
            };
            Quaternion tiltedTool = hand.localRotation;
            for (float time = 0; time < pause && visible(); time += Time.unscaledDeltaTime)
            {
                if (action == ActionKind.Fertilize)
                    hand.localRotation = tiltedTool * Quaternion.Euler(Mathf.Sin(time * 18) * 8, 0, 0);
                yield return null;
            }
            for (float time = 0; time < RecoverSeconds && visible(); time += Time.unscaledDeltaTime)
            {
                WorkPose(1 - Mathf.SmoothStep(0, 1, time / RecoverSeconds), carry, reach, tilt);
                yield return null;
            }

            yield return Run(work, exit, visible, action == ActionKind.Return || action == ActionKind.Harvest);
            root.gameObject.SetActive(false);
            if (prop != null)
                UnityEngine.Object.Destroy(prop.gameObject);
            if (flower != null)
                UnityEngine.Object.Destroy(flower.gameObject);
        }

        Vector3 OutsideView(Vector3 start, Vector3 direction)
        {
            for (float distance = .38f; distance <= 3.5f; distance += .15f)
            {
                var candidate = start + direction * distance;
                var viewport = view.WorldToViewportPoint(candidate + Vector3.up * .15f);
                if (viewport.z <= .05f || viewport.x < -.17f || viewport.x > 1.17f || viewport.y < -.17f)
                    return candidate;
            }
            return start + direction * 3.5f;
        }

        IEnumerator Run(Vector3 from, Vector3 to, Func<bool> visible, bool carrying)
        {
            root.position = from;
            root.rotation = Quaternion.LookRotation(to - from, Vector3.up);
            float duration = Mathf.Clamp(Vector3.Distance(from, to) / .95f, .60f, 1.55f);
            for (float time = 0; time < duration && visible(); time += Time.unscaledDeltaTime)
            {
                float step = Mathf.Sin(time * 23);
                root.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0, 1, time / duration));
                body.localPosition = Vector3.up * (Mathf.Abs(step) * .019f);
                body.localRotation = Quaternion.Euler(9, 0, step * 4);
                leftFoot.localRotation = Quaternion.Euler(step * 49, 0, 0);
                rightFoot.localRotation = Quaternion.Euler(-step * 49, 0, 0);
                leftArm.localRotation = Quaternion.Euler(carrying ? -77 : -step * 43, 0, -16);
                rightArm.localRotation = Quaternion.Euler(carrying ? -77 : step * 43, 0, 16);
                tail.localRotation = Quaternion.Euler(5, step * 23, 0);
                hand.SetLocalPositionAndRotation(new Vector3(0, .105f, .126f), Quaternion.identity);
                yield return null;
            }
        }

        void WorkPose(float amount, Vector3 carry, Vector3 reach, float tilt)
        {
            body.localPosition = Vector3.down * (.025f * amount);
            body.localRotation = Quaternion.Euler(25 * amount, 0, -5 * amount);
            leftFoot.localRotation = rightFoot.localRotation = Quaternion.identity;
            leftArm.localRotation = Quaternion.Euler(-75 - 38 * amount, 0, -13);
            rightArm.localRotation = Quaternion.Euler(-75 - 46 * amount, 0, 13);
            hand.position = root.TransformPoint(Vector3.Lerp(carry, reach, amount));
            hand.rotation = root.rotation * Quaternion.Euler(tilt * amount, 0, 0);
        }
    }
}
