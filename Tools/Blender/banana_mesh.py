# Builds SM_Banana_LOD0 / SM_Banana_LOD1 in Blender (run via Unity MCP blender_bridge run_python,
# or Blender's Text Editor). Notes: Docs/Tech/Muz Modeli.md
#
# Layout matches ProceduralBananaMesh: body ~0.21 m along X, bent up, pentagonal (5-ridge) section,
# material slot 0 = peel (tinted per variant in Unity), slot 1 = stem end + blossom tip (dark brown).
# Blender axes: length X, bend +Z. After glb import Unity has the stem on +X, so the copy into
# Assets/_Project/Meshes/SM_Banana_LOD*.asset rotates 180 deg around Y (stem back on -X, winding kept).
import bpy, bmesh, math
from mathutils import Vector

L, BEND, R = 0.21, 0.035, 0.021
Y = Vector((0, 1, 0))


def mat(name, hexc):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    h = hexc.lstrip('#')
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    c = [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
    m.diffuse_color = (*c, 1)
    m.use_nodes = True
    b = m.node_tree.nodes.get("Principled BSDF")
    b.inputs["Base Color"].default_value = (*c, 1)
    b.inputs["Roughness"].default_value = 0.7
    return m


PEEL, CAP = mat("Banana_Peel", "#FFD83A"), mat("Banana_Cap", "#5B3A1E")


def center(t):
    return Vector(((t - 0.5) * L, 0, BEND * 4 * t * (1 - t)))


def tangent(t):
    return Vector((L, 0, BEND * 4 * (1 - 2 * t))).normalized()


def ring(bm, c, tan, r, squash=0.92):
    n = Vector((-tan.z, 0, tan.x))
    return [bm.verts.new(c + r * (math.cos(a) * squash * n + math.sin(a) * Y))
            for a in (2 * math.pi * k / 5 for k in range(5))]


def bridge(bm, a, b, mi):
    for k in range(5):
        k1 = (k + 1) % 5
        bm.faces.new((a[k], a[k1], b[k1], b[k])).material_index = mi


def build(name, ts, fs, stem, tip_ring):
    """ts/fs: body ring positions (0 = stem end, 1 = tip) and radius factors.
    stem: (distance back from the body, radius factor, material) rings; tip_ring adds a brown collar."""
    bm = bmesh.new()
    rings = [ring(bm, center(t), tangent(t), R * f) for t, f in zip(ts, fs)]
    for a, b in zip(rings, rings[1:]):
        bridge(bm, a, b, 0)
    c0, t0, prev = center(0), tangent(0), rings[0]
    for d, f, mi in stem:
        nxt = ring(bm, c0 - t0 * d, t0, R * f)
        bridge(bm, prev, nxt, mi)
        prev = nxt
    bm.faces.new(list(reversed(prev))).material_index = 1
    c1, t1, prev = center(1), tangent(1), rings[-1]
    if tip_ring:
        nxt = ring(bm, c1 + t1 * 0.003, t1, R * fs[-1] * 0.6)
        bridge(bm, prev, nxt, 1)
        prev = nxt
    p = bm.verts.new(c1 + t1 * 0.007)
    for k in range(5):
        bm.faces.new((prev[k], prev[(k + 1) % 5], p)).material_index = 1
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    me = bpy.data.meshes.get(name) or bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    me.materials.append(PEEL)
    me.materials.append(CAP)
    for poly in me.polygons:
        poly.use_smooth = False  # flat shaded low-poly (Art Design)
    ob = bpy.data.objects.get(name) or bpy.data.objects.new(name, me)
    ob.data = me
    if ob.name not in bpy.context.scene.collection.objects:
        bpy.context.scene.collection.objects.link(ob)
    return ob, len(me.polygons)


lod0, n0 = build("SM_Banana_LOD0",
                 [0, 0.06, 0.15, 0.28, 0.42, 0.56, 0.70, 0.82, 0.91, 1.0],
                 [0.30, 0.42, 0.78, 0.97, 1.0, 1.0, 0.95, 0.80, 0.60, 0.40],
                 [(0.009, 0.27, 0), (0.019, 0.24, 0), (0.025, 0.23, 1)], True)   # 138 tris
lod1, n1 = build("SM_Banana_LOD1",
                 [0, 0.22, 0.5, 0.78, 1.0],
                 [0.30, 0.92, 1.0, 0.85, 0.42],
                 [(0.020, 0.25, 0)], False)                                       # 58 tris
lod0.location = (0, 0, 0)
lod1.location = (0, 0.08, 0)
print("LOD0 tris", n0, "LOD1 tris", n1)
