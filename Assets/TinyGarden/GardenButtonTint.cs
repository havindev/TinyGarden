using UnityEngine;
using UnityEngine.UI;

namespace TinyGarden
{
    internal sealed class GardenButtonTint : BaseMeshEffect
    {
        internal bool Primary;

        public override void ModifyMesh(VertexHelper vertices)
        {
            if (!IsActive() || vertices.currentVertCount == 0)
                return;

            Rect rect = graphic.rectTransform.rect;
            var vertex = new UIVertex();
            for (int i = 0; i < vertices.currentVertCount; i++)
            {
                vertices.PopulateUIVertex(ref vertex, i);
                float height = Mathf.InverseLerp(rect.yMin, rect.yMax, vertex.position.y);
                Color bottom = Primary ? new Color(.79f, .84f, .78f) : new Color(.92f, .87f, .75f);
                Color top = Primary ? new Color(1.24f, 1.16f, 1.10f) : Color.white;
                vertex.color = (Color)vertex.color * Color.Lerp(bottom, top, height);
                vertices.SetUIVertex(vertex, i);
            }
        }
    }
}
