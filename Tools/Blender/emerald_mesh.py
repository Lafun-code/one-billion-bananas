# Builds SM_BananaEmerald_LOD0 / LOD1: the emerald banana as a cut gem (run via Unity MCP blender_bridge
# run_python, or Blender's Text Editor). Notes: Docs/Tech/Muz Modeli.md
#
# Same layout as banana_mesh.py (body ~0.21 m along X, bent up +Z, stem at -X) so it drops into every banana
# slot. Section: hexagon whose rings turn by half a step each time -> triangular facets like a cut gem; pointed
# crystal ends instead of a rounded tip. Slot 0 = gem body (tinted in Unity), slot 1 = small stem stub.
# Same import/copy route as the normal banana (180 deg around Y when copying into the .asset).
import bpy, bmesh, math
from mathutils import Vector

L, BEND, R, SIDES = 0.21, 0.035, 0.023, 6
Y = Vector((0, 1, 0))


def mat(name, hexc):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    h = hexc.lstrip('#')
    c = [int(h[i:i + 2], 16) / 255 for i in (0, 2, 4)]
    c = [x / 12.92 if x <= 0.04045 else ((x + 0.055) / 1.055) ** 2.4 for x in c]
    m.diffuse_color = (*c, 1)
    return m


GEM, STEM = mat("Emerald_Gem", "#1FA968"), mat("Banana_Cap", "#5B3A1E")


def center(t):
    return Vector(((t - 0.5) * L, 0, BEND * 4 * t * (1 - t)))


def tangent(t):
    return Vector((L, 0, BEND * 4 * (1 - 2 * t))).normalized()


def ring(bm, c, tan, r, twist):
    n = Vector((-tan.z, 0, tan.x))
    return [bm.verts.new(c + r * (math.cos(a) * 0.9 * n + math.sin(a) * Y))
            for a in (2 * math.pi * (k + twist) / SIDES for k in range(SIDES))]


def bridge_twisted(bm, a, b, mi):
    # b is turned half a step against a: two triangles per side -> gem facets
    for k in range(SIDES):
        k1 = (k + 1) % SIDES
        bm.faces.new((a[k], a[k1], b[k])).material_index = mi
        bm.faces.new((a[k1], b[k1], b[k])).material_index = mi


def cone(bm, rim, apex, mi, flip):
    p = bm.verts.new(apex)
    for k in range(SIDES):
        v = (rim[k], rim[(k + 1) % SIDES], p)
        bm.faces.new(tuple(reversed(v)) if flip else v).material_index = mi


def build(name, ts, fs, stem_len):
    bm = bmesh.new()
    rings = [ring(bm, center(t), tangent(t), R * f, 0.5 * (i % 2)) for i, (t, f) in enumerate(zip(ts, fs))]
    for a, b in zip(rings, rings[1:]):
        bridge_twisted(bm, a, b, 0)
    # stem end: short brown stub, then a flat cap
    c0, t0 = center(0), tangent(0)
    stub = ring(bm, c0 - t0 * stem_len, t0, R * fs[0] * 0.8, 0)
    s = ring(bm, c0, t0, R * fs[0] * 0.8, 0)
    # shoulder: first gem ring narrows into the stub (same twist -> straight quads)
    for k in range(SIDES):
        k1 = (k + 1) % SIDES
        bm.faces.new((s[k], s[k1], rings[0][k1], rings[0][k])).material_index = 0
    for k in range(SIDES):
        k1 = (k + 1) % SIDES
        bm.faces.new((stub[k], stub[k1], s[k1], s[k])).material_index = 1
    bm.faces.new(list(reversed(stub))).material_index = 1
    # blossom end: crystal point
    c1, t1 = center(1), tangent(1)
    cone(bm, rings[-1], c1 + t1 * 0.005, 0, False)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    bmesh.ops.triangulate(bm, faces=bm.faces)
    me = bpy.data.meshes.get(name) or bpy.data.meshes.new(name)
    me.materials.clear()  # slots first: to_mesh clamps face material indices to the existing slots
    me.materials.append(GEM)
    me.materials.append(STEM)
    bm.to_mesh(me)
    bm.free()
    for poly in me.polygons:
        poly.use_smooth = False  # hard facets
    ob = bpy.data.objects.get(name) or bpy.data.objects.new(name, me)
    ob.data = me
    if ob.name not in bpy.context.scene.collection.objects:
        bpy.context.scene.collection.objects.link(ob)
    return ob, len(me.polygons)


lod0, n0 = build("SM_BananaEmerald_LOD0",
                 [0, 0.12, 0.30, 0.50, 0.70, 0.86],
                 [0.45, 0.85, 1.0, 1.0, 0.9, 0.6], 0.022)
lod1, n1 = build("SM_BananaEmerald_LOD1",
                 [0, 0.35, 0.70, 0.86],
                 [0.45, 1.0, 0.9, 0.6], 0.018)
lod0.location = (0, 0, 0)
lod1.location = (0, 0.08, 0)
print("Emerald LOD0 tris", n0, "LOD1 tris", n1,
      "stem faces", sum(p.material_index == 1 for p in lod0.data.polygons))
