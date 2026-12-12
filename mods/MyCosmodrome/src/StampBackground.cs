using UnityEngine;
using UnityEngine.UI;

namespace UniversumMods.MyCosmodrome
{
    // The original lettering is baked into the translucent resource bar.
    internal sealed class StampBackground : BaseMeshEffect
    {
        // Sprite coordinates in pixels, measured from the bottom left.
        const float Width = 1296, Height = 237;
        const float Left = 337, Right = 485, Bottom = 45, Top = 67;
        internal static readonly Vector2 Center = new Vector2(
            (Left + Right) / (2 * Width), (Bottom + Top) / (2 * Height));

        internal static bool Supports(Image image)
        {
            if (!image || image.type != Image.Type.Simple || image.useSpriteMesh) return false;
            var sprite = image.overrideSprite;
            return sprite && sprite.name == "Cos_Resource_Holder" &&
                sprite.rect.width == Width && sprite.rect.height == Height;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            if (!IsActive() || mesh.currentVertCount != 4 || !Supports(graphic as Image)) return;
            UIVertex min = default, max = default;
            mesh.PopulateUIVertex(ref min, 0);
            mesh.PopulateUIVertex(ref max, 2);
            mesh.Clear();

            // Keep the four surrounding regions unchanged. Sample the clean strip
            // immediately to the left at the same height for the stamp's background.
            Quad(0, 0, Width, Bottom);
            Quad(0, Top, Width, Height);
            Quad(0, Bottom, Left, Top);
            Quad(Right, Bottom, Width, Top);
            Quad(Left, Bottom, Right, Top, Left - Right);

            void Quad(float x0, float y0, float x1, float y1, float offset = 0)
            {
                int i = mesh.currentVertCount;
                Add(x0, y0, offset);
                Add(x0, y1, offset);
                Add(x1, y1, offset);
                Add(x1, y0, offset);
                mesh.AddTriangle(i, i + 1, i + 2);
                mesh.AddTriangle(i + 2, i + 3, i);
            }

            void Add(float x, float y, float offset)
            {
                var v = min;
                v.position.x = Mathf.Lerp(min.position.x, max.position.x, x / Width);
                v.position.y = Mathf.Lerp(min.position.y, max.position.y, y / Height);
                v.uv0.x = Mathf.Lerp(min.uv0.x, max.uv0.x, (x + offset) / Width);
                v.uv0.y = Mathf.Lerp(min.uv0.y, max.uv0.y, y / Height);
                mesh.AddVert(v);
            }
        }
    }
}
