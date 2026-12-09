using BillionBananas.Core;
using UnityEngine;

namespace BillionBananas.Gameplay
{
    /// <summary>
    /// Look of the special banana kinds (Docs/Design/Art Design.md §3/§5). Normal bananas keep each visual's own
    /// <c>BodyMaterials</c> tint variants; the kinds come after them as extra instancing groups:
    /// group = normals + (kind − 1), see <see cref="KindGroups"/>.
    /// </summary>
    [CreateAssetMenu(menuName = "Billion Bananas/Banana Kind Art", fileName = "BananaKindArt")]
    public sealed class BananaKindArt : ScriptableObject
    {
        [Tooltip("Peel (submesh 0) of green, unripe bananas.")]
        public Material Unripe;
        [Tooltip("Peel of golden bananas (emissive glow).")]
        public Material Golden;
        [Tooltip("Body of emerald bananas (gem green, light emissive).")]
        public Material Emerald;
        [Tooltip("Optional stem/tip (submesh 1) of emerald bananas; empty = the visual's TipMaterial.")]
        public Material EmeraldTip;
        [Tooltip("Faceted crystal banana (same layout as SM_Banana_*: X long, bend +Y, stem −X). LOD0 = in hand.")]
        public Mesh EmeraldMesh;
        [Tooltip("Cheaper crystal banana for the pile / streams; empty = EmeraldMesh.")]
        public Mesh EmeraldMeshLod1;

        public Material Body(BananaKind kind)
        {
            switch (kind)
            {
                case BananaKind.Unripe: return Unripe;
                case BananaKind.Golden: return Golden;
                case BananaKind.Emerald: return Emerald;
                default: return null;
            }
        }

        public Mesh MeshFor(BananaKind kind, bool lod0)
        {
            if (kind != BananaKind.Emerald) return null;
            if (lod0) return EmeraldMesh != null ? EmeraldMesh : EmeraldMeshLod1;
            return EmeraldMeshLod1 != null ? EmeraldMeshLod1 : EmeraldMesh;
        }
    }

    /// <summary>
    /// Instancing group layout shared by every banana visual: groups [0, normals) are the normal tint variants
    /// (<c>BodyMaterials</c>), then one group per special kind (Unripe, Golden, Emerald) when a <see cref="BananaKindArt"/>
    /// is set.
    /// </summary>
    public readonly struct KindGroups
    {
        public readonly int Normals;
        public readonly BananaKindArt Art;

        public KindGroups(Material[] bodyMaterials, BananaKindArt art)
        {
            Normals = Mathf.Max(1, bodyMaterials != null ? bodyMaterials.Length : 0);
            Art = art;
        }

        public int Count => Normals + (Art != null ? BananaKinds.Count - 1 : 0);

        public BananaKind KindOf(int group) =>
            Art == null || group < Normals ? BananaKind.Normal : (BananaKind)(group - Normals + 1);

        /// <summary>Group of a banana of <paramref name="kind"/>; normals use <paramref name="normalVariant"/> (wrapped).</summary>
        public int GroupOf(BananaKind kind, int normalVariant)
        {
            if (kind == BananaKind.Normal || Art == null) return ((normalVariant % Normals) + Normals) % Normals;
            return Normals + (int)kind - 1;
        }

        public Material Body(int group, Material[] bodyMaterials)
        {
            var kind = KindOf(group);
            if (kind != BananaKind.Normal)
            {
                var m = Art.Body(kind);
                if (m != null) return m;
                group = 0;
            }
            return bodyMaterials != null && group < bodyMaterials.Length ? bodyMaterials[group] : null;
        }

        public Material Tip(int group, Material tipMaterial)
        {
            if (Art != null && Art.EmeraldTip != null && KindOf(group) == BananaKind.Emerald) return Art.EmeraldTip;
            return tipMaterial;
        }

        public Mesh MeshFor(int group, Mesh normalMesh, bool lod0 = false)
        {
            if (Art == null) return normalMesh;
            var m = Art.MeshFor(KindOf(group), lod0);
            return m != null ? m : normalMesh;
        }

        /// <summary>
        /// Group for a count-only banana (carriers, flows): its kind is rolled from a stable hash of
        /// <paramref name="index"/>, so a stream shows green (and, rarely, golden) bananas at their real share.
        /// </summary>
        public int GroupForIndex(int index, int salt = 0)
        {
            uint h = (uint)index * 0x9E3779B1U ^ (uint)salt * 0x85EBCA6BU;
            h ^= h >> 16; h *= 0x7FEB352DU; h ^= h >> 15; h *= 0x846CA68BU; h ^= h >> 16;
            var kind = BananaKinds.Roll((h & 0xFFFFFF) / 16777216.0);
            return GroupOf(kind, index);
        }
    }
}
