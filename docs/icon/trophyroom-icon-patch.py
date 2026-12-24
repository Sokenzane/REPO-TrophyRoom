src=open('render3d.py').read()
src=src.replace('    "MonsterBait":     (1.00, 0.22, 0.62),\n','    "MonsterBait":     (1.00, 0.22, 0.62),\n    "TrophyRoom":      (0.80, 0.84, 0.92),\n')
fn='''def trophyroom(acc):
    """A battered gold cup on its wooden base, its dusty sheet sliding off to the right."""
    g = mat("cup", (0.95, 0.62, 0.20), rough=0.24, metal=1.0)
    root_z = TOP + 0.30
    # base: two steps of dark wood and a brass plate
    w = wood_mat("base", (0.05, 0.022, 0.012), (0.12, 0.05, 0.025))
    b1 = link(bevel(box((0.66, 0.60, 0.12), (0, 0, TOP + 0.06)), 0.02), w)
    b2 = link(bevel(box((0.52, 0.46, 0.18), (0, 0, TOP + 0.21)), 0.02), w)
    pl = link(bevel(box((0.34, 0.02, 0.10), (0, -0.235, TOP + 0.21)), 0.006), g)
    # cup: outside up, over the rim, inside down
    prof = [(0.20, 0), (0.205, 0.025), (0.17, 0.05), (0.075, 0.09), (0.055, 0.15), (0.085, 0.185), (0.085, 0.205),
            (0.06, 0.235), (0.11, 0.275), (0.24, 0.35), (0.325, 0.47), (0.365, 0.62), (0.385, 0.78), (0.415, 0.82),
            (0.415, 0.845), (0.385, 0.85), (0.355, 0.80), (0.335, 0.62), (0.295, 0.48), (0.20, 0.37), (0.02, 0.33)]
    cup = lathe("cupbody", prof, segs=96)
    cup.location = (0, 0, root_z)
    link(smooth(cup), g)
    cup.modifiers.new("sub", "SUBSURF").render_levels = 1
    # handles
    hs = []
    for sx in (-1, 1):
        cu = bpy.data.curves.new("handle", "CURVE"); cu.dimensions = "3D"
        cu.bevel_depth = 0.036; cu.bevel_resolution = 6; cu.resolution_u = 24; cu.use_fill_caps = True
        sp = cu.splines.new("BEZIER")
        pts = [(0.35, 0.72), (0.60, 0.72), (0.56, 0.48), (0.27, 0.41)]
        sp.bezier_points.add(len(pts) - 1)
        for bp, (x, z) in zip(sp.bezier_points, pts):
            bp.co = (sx * x, 0, z); bp.handle_left_type = bp.handle_right_type = "AUTO"
        h = bpy.data.objects.new("handle", cu); bpy.context.collection.objects.link(h)
        h.location = (0, 0, root_z); cu.materials.append(g)
        bpy.context.view_layer.update()
        hm = bpy.data.meshes.new_from_object(h.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        h2 = bpy.data.objects.new("handlemesh", hm); bpy.context.collection.objects.link(h2)
        h2.location = h.location; bpy.data.objects.remove(h); smooth(h2)
        hs.append(h2)
    # raised star, centred on the cup and wrapped on the curve of the bowl
    bm = bmesh.new()
    pt = lambda i, k=1: ((0.165 if i % 2 == 0 else 0.070) * k * math.sin(i * math.pi / 5), 0, (0.165 if i % 2 == 0 else 0.070) * k * math.cos(i * math.pi / 5))
    mid = bm.verts.new((0, 0, 0))
    vs = [bm.verts.new(pt(i)) for i in range(10)]
    for i in range(10):
        bm.faces.new((mid, vs[i], vs[(i + 1) % 10]))
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=7, use_grid_fill=True)
    outer = [(0.11, 0.275), (0.24, 0.35), (0.325, 0.47), (0.365, 0.62), (0.385, 0.78)]
    def rad(z):
        for (r0, z0), (r1, z1) in zip(outer, outer[1:]):
            if z <= z1: return r0 + (r1 - r0) * (z - z0) / (z1 - z0)
        return outer[-1][0]
    for v in bm.verts:
        z = 0.615 + v.co.z; r = rad(z) + 0.004; t = v.co.x / r
        v.co = (r * math.sin(t), -r * math.cos(t), z)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new("star"); bm.to_mesh(me); bm.free()
    st = bpy.data.objects.new("star", me); bpy.context.collection.objects.link(st)
    st.location = (0, 0, root_z)
    so = st.modifiers.new("s", "SOLIDIFY"); so.thickness = 0.045; so.offset = 0
    link(bevel(st, 0.006), mat("star", (0.95, 0.86, 0.66), rough=0.45, metal=0.35))
    # the sheet: real cloth, held on the rim, simulated then frozen
    bpy.ops.mesh.primitive_grid_add(x_subdivisions=64, y_subdivisions=64, size=1.62, location=(0.78, 0.30, root_z + 0.93))
    c = bpy.context.object; c.name = "sheet"
    c.rotation_euler = (0, 0, math.radians(28))
    for ob in (b1, b2, cup, *hs, bpy.data.objects["top"], bpy.data.objects["plinth"]):
        ob.modifiers.new("col", "COLLISION"); ob.collision.thickness_outer = 0.012; ob.collision.cloth_friction = 40
    vg = c.vertex_groups.new(name="pin")
    bpy.context.view_layer.update()
    pins = [v.index for v in c.data.vertices if (lambda p: 0.05 < math.hypot(p.x, p.y) < 0.38 and p.x > 0.17)(c.matrix_world @ v.co)]
    vg.add(pins, 0.35, "REPLACE")
    cm = c.modifiers.new("cloth", "CLOTH")
    cs = cm.settings; cs.quality = 5; cs.mass = 0.25; cs.bending_stiffness = 0.35; cs.vertex_group_mass = "pin"
    cs.tension_stiffness = cs.compression_stiffness = 18
    cm.collision_settings.use_self_collision = False
    cm.collision_settings.distance_min = 0.012
    cm.point_cache.frame_end = 70
    import time; t0 = time.time()
    sc = bpy.context.scene
    for f in range(1, 71):
        sc.frame_set(f)
    print("cloth", time.time() - t0, flush=True)
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(c.evaluated_get(dg))
    c.modifiers.clear(); c.data = me
    c.modifiers.new("t", "SOLIDIFY").thickness = 0.008
    sb = c.modifiers.new("sub", "SUBSURF"); sb.render_levels = 2
    link(smooth(c), mat("linen", (0.62, 0.57, 0.48), rough=0.95))
    # bigger in frame, a touch to the left so the stamp stays clear
    e = bpy.data.objects.new("all", None); bpy.context.collection.objects.link(e)
    for ob in (b1, b2, pl, cup, st, c, *hs):
        ob.parent = e
    k = 1.2
    e.scale = (k, k, k); e.location = (-0.06, 0, TOP * (1 - k))
    bpy.ops.object.light_add(type="AREA", location=(-2.6, -2.2, 1.2))
    a = bpy.context.object; a.data.energy = 55; a.data.color = (1, .9, .75); a.data.size = 1.2
    look_at(a, (0, 0, 1.1))


DRAW = {'''
src=src.replace('DRAW = {',fn,1).replace('"MonsterBait": monsterbait}','"MonsterBait": monsterbait, "TrophyRoom": trophyroom}')
open('render3d_new.py','w').write(src)
