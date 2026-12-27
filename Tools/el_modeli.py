# El modellerini Blender'da üretir: 4 biçim (Relaxed, Flat, Pinch, Point), sağ el kanonik.
# Çalıştırma: blender.exe -b --python Tools/el_modeli.py
# Çıktı: Assets/Resources/Models/Hands.bytes ve Builds/anim/el-onizleme.png
import bpy, bmesh, math, os, struct, sys
from mathutils import Vector, Quaternion

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Models', 'Hands.bytes')
PREVIEW = os.path.join(ROOT, 'Builds', 'anim', 'el-onizleme.png')
STUB_END = 0.035
VOXEL = 0.0018
SHAPES = ['Relaxed', 'Flat', 'Pinch', 'Point']


PARTS = []


def clear():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    PARTS.clear()


def ellipsoid(center, radii, quat=None):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=20, ring_count=12, radius=1, location=center)
    o = bpy.context.object
    o.scale = radii
    if quat is not None:
        o.rotation_mode = 'QUATERNION'
        o.rotation_quaternion = quat
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    PARTS.append(o)
    return o


def capsule(a, b, r, r2=None):
    a = Vector(a); b = Vector(b); d = b - a; L = d.length
    if L < 1e-6:
        return ellipsoid(a, (r, r, r))
    q = d.to_track_quat('Z', 'Y')
    rr = r if r2 is None else r2
    o = ellipsoid((a + b) * 0.5, (r, r, L * 0.5 + r * 0.55), q)
    if rr != r:
        o.scale = (rr / r, rr / r, 1)
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    return o


def wrist_cylinder(rx, rz, y0, y1):
    bpy.ops.mesh.primitive_cylinder_add(vertices=24, radius=1, depth=1, location=(0, (y0 + y1) * 0.5, 0))
    o = bpy.context.object
    o.scale = (rx, rz, abs(y1 - y0))
    o.rotation_mode = 'XYZ'; o.rotation_euler = (math.pi / 2, 0, 0)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    PARTS.append(o)
    return o


def finger(base, l1, l2, d1, d2, r1, r2=None):
    base = Vector(base)
    d1 = Vector(d1).normalized(); d2 = Vector(d2).normalized()
    p1 = base + d1 * l1
    p2 = p1 + d2 * l2
    a = base - d1 * 0.006
    capsule(a, p1, r1)
    capsule(p1, p2, r1 * 0.9 if r2 is None else r2)


def build_objects(shape):
    clear()
    # avuç: dolgun, yassı yuvarlatılmış elipsoid; sağ elde avuç -x'e bakar, başparmak +z'de
    ellipsoid((0, -0.027, 0), (0.0200, 0.033, 0.0400))
    # parmak köklerini avuca bağlayan dolgun boğum yastığı
    ellipsoid((0, -0.052, 0), (0.0165, 0.0155, 0.0390))
    # başparmak kökü (tenar) dolgunluğu
    ellipsoid((-0.008, -0.022, 0.028), (0.016, 0.022, 0.019))
    # kısa bilek silindiri (kolun içine girer)
    wrist_cylinder(0.0215, 0.0312, -0.006, 0.048)

    zs = [0.0345, 0.0115, -0.0115, -0.0345]
    lens = [0.044, 0.049, 0.044, 0.034]
    rads = [0.0090, 0.0092, 0.0089, 0.0086]
    fan = [0.07, 0.02, -0.02, -0.07]

    if shape == 'Relaxed':
        for i in range(4):
            b = (-0.003, -0.050, zs[i])
            d1 = (-0.14, -1.0, fan[i] * 0.7)
            d2 = (-0.42, -0.90, fan[i] * 1.0)
            finger(b, lens[i] * 0.52, lens[i] * 0.48, d1, d2, rads[i], rads[i] * 0.88)
        # başparmak hafif kıvrık, işaret parmağının yanında
        capsule((-0.010, -0.018, 0.033), (-0.016, -0.050, 0.045), 0.0112)
        capsule((-0.016, -0.050, 0.045), (-0.022, -0.077, 0.037), 0.0100)
    elif shape == 'Flat':
        for i in range(4):
            b = (-0.003, -0.050, zs[i])
            d1 = (0.0, -1.0, fan[i] * 0.85)
            d2 = (0.0, -1.0, fan[i] * 1.15)
            finger(b, lens[i] * 0.52, lens[i] * 0.48, d1, d2, rads[i], rads[i] * 0.88)
        # başparmak yana açık
        capsule((-0.010, -0.018, 0.032), (-0.016, -0.046, 0.054), 0.0112)
        capsule((-0.016, -0.046, 0.054), (-0.022, -0.070, 0.070), 0.0100)
    elif shape == 'Point':
        # işaret parmağı uzun düz
        b = (-0.003, -0.050, 0.033)
        finger(b, 0.025, 0.023, (0.0, -1.0, 0.02), (0.0, -1.0, 0.03), 0.0100, 0.0088)
        for i in (1, 2, 3):
            b = (-0.003, -0.050, zs[i])
            d1 = (-0.45, -0.90, fan[i] * 0.7)
            d2 = (-0.88, -0.45, fan[i] * 0.8)
            finger(b, lens[i] * 0.46, lens[i] * 0.42, d1, d2, rads[i], rads[i] * 0.86)
        # başparmak kıvrık
        capsule((-0.010, -0.018, 0.033), (-0.017, -0.048, 0.046), 0.0112)
        capsule((-0.017, -0.048, 0.046), (-0.024, -0.073, 0.027), 0.0100)
    else:  # Pinch: başparmak ile işaret uç uca, ötekiler kıvrık
        G = (-0.016, -0.072, 0.034)
        # işaret: kıvrılıp ucu başparmağa değer
        capsule((-0.003, -0.050, 0.034), (-0.009, -0.062, 0.032), 0.0090)
        capsule((-0.009, -0.062, 0.032), G, 0.0084)
        # başparmak: dışa doğru kavis yapıp uçta işarete değer
        capsule((-0.010, -0.020, 0.034), (-0.016, -0.048, 0.066), 0.0112)
        capsule((-0.016, -0.048, 0.066), G, 0.0098)
        for i in (1, 2, 3):
            b = (-0.003, -0.050, zs[i])
            d1 = (-0.42, -0.91, fan[i] * 0.6)
            d2 = (-0.85, -0.52, fan[i] * 0.8)
            finger(b, lens[i] * 0.46, lens[i] * 0.42, d1, d2, rads[i], rads[i] * 0.86)

    # birleştir
    objs = list(PARTS)
    bpy.ops.object.select_all(action='DESELECT')
    for o in objs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.object.join()
    obj = bpy.context.object
    obj.name = 'hand_' + shape
    return obj


def apply_mod(obj, mod):
    bpy.context.view_layer.objects.active = obj
    bpy.ops.object.modifier_apply(modifier=mod.name)


def remesh_smooth(obj):
    m = obj.modifiers.new('Remesh', 'REMESH'); m.mode = 'VOXEL'; m.voxel_size = VOXEL
    apply_mod(obj, m)
    s = obj.modifiers.new('Smooth', 'SMOOTH'); s.factor = 0.5; s.iterations = 6
    apply_mod(obj, s)


def tri_count(mesh):
    mesh.calc_loop_triangles()
    return len(mesh.loop_triangles)


def keep_largest(obj):
    # voxel remesh'in bıraktığı minik ada parçalarını at; el tek parça kalsın
    me = obj.data
    bm = bmesh.new(); bm.from_mesh(me)
    seen = set(); comps = []
    for v in bm.verts:
        if v in seen: continue
        st = [v]; seen.add(v); comp = []
        while st:
            x = st.pop(); comp.append(x)
            for e in x.link_edges:
                y = e.other_vert(x)
                if y not in seen: seen.add(y); st.append(y)
        comps.append(comp)
    if len(comps) > 1:
        comps.sort(key=len, reverse=True)
        for comp in comps[1:]:
            bmesh.ops.delete(bm, geom=comp, context='VERTS')
    bm.to_mesh(me); bm.free(); me.update()


def decimate_to(obj, target):
    # oransal küçültme: hedef üçgen sayısına yakın kalana kadar oranı ayarla
    ratio = min(1.0, target / max(1, tri_count(obj.data)))
    last = None
    for _ in range(8):
        tmp = obj.copy(); tmp.data = obj.data.copy(); bpy.context.collection.objects.link(tmp)
        m = tmp.modifiers.new('Dec', 'DECIMATE'); m.decimate_type = 'COLLAPSE'; m.ratio = ratio; m.use_collapse_triangulate = True
        apply_mod(tmp, m)
        n = tri_count(tmp.data)
        if 260 <= n <= 420 and n >= 300:
            last = tmp; break
        ratio *= target / max(1, n)
        if last is None or abs(n - target) < abs(tri_count(last.data) - target): pass
        last = tmp
    for o in list(bpy.context.selected_objects):
        o.select_set(False)
    return last


def cut_wrist(obj):
    me = obj.data
    bm = bmesh.new(); bm.from_mesh(me)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=0.00001,
                           plane_co=(0, STUB_END, 0), plane_no=(0, 1, 0), clear_outer=True, clear_inner=False)
    # kalan yüzleri üçgenle
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    # normalleri düzgünleştir
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    bm.to_mesh(me); bm.free(); me.update()


def analyze(mesh):
    mesh.calc_loop_triangles()
    tris = len(mesh.loop_triangles)
    bm = bmesh.new(); bm.from_mesh(mesh); bm.verts.ensure_lookup_table(); bm.edges.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    # bağlı parça sayısı
    seen = set(); comps = 0
    for v in bm.verts:
        if v in seen: continue
        comps += 1; stack = [v]; seen.add(v)
        while stack:
            x = stack.pop()
            for e in x.link_edges:
                y = e.other_vert(x)
                if y not in seen: seen.add(y); stack.append(y)
    bnd = [e for e in bm.edges if len(e.link_faces) == 1]
    nonman = [e for e in bm.edges if len(e.link_faces) > 2]
    bv = set(v for e in bnd for v in e.verts)
    bx = [v.co.x for v in bv]; bz = [v.co.z for v in bv]; by = [v.co.y for v in bv]
    ring = None
    if bv:
        ring = ((max(bx) - min(bx)) * 0.5, (max(bz) - min(bz)) * 0.5, min(by), max(by))
    # sınır kenarları tek halka mı
    bd = dict((v, []) for v in bv)
    for e in bnd:
        a, b = e.verts; bd[a].append(b); bd[b].append(a)
    ring_ok = len(bv) > 2 and all(len(bd[v]) == 2 for v in bv)
    bm.free()
    return tris, comps, len(bnd), len(bv), len(nonman), ring, ring_ok


def export_model(shape):
    obj = build_objects(shape)
    remesh_smooth(obj)
    keep_largest(obj)
    obj = decimate_to(obj, 390)
    cut_wrist(obj)
    # düzgün yumuşak normaller
    for p in obj.data.polygons:
        p.use_smooth = True
    obj.data.update()
    tris, comps, nb, nv, nm, ring, ring_ok = analyze(obj.data)
    me = obj.data
    bm = bmesh.new(); bm.from_mesh(me); bm.normal_update()
    verts = [(v.co.x, v.co.y, v.co.z) for v in bm.verts]
    normals = [(v.normal.x, v.normal.y, v.normal.z) for v in bm.verts]
    idx = {}
    for i, v in enumerate(bm.verts):
        idx[v] = i
    me.calc_loop_triangles()
    tris_idx = []
    for lt in me.loop_triangles:
        for vi in lt.vertices:
            # loop_triangles vertices are mesh vertex indices; bm.verts order same as mesh after from_mesh
            tris_idx.append(vi)
    bm.free()
    # normal uzunluk kontrolü
    for n in normals:
        l = math.sqrt(n[0] * n[0] + n[1] * n[1] + n[2] * n[2])
        if l < 1e-5:
            raise RuntimeError(shape + ': sıfır normal')
    info = dict(tris=tris, comps=comps, boundary_edges=nb, boundary_verts=nv, nonmanifold=nm, ring=ring, ring_ok=ring_ok,
                verts=len(verts), miny=min(v[1] for v in verts), maxy=max(v[1] for v in verts),
                minx=min(v[0] for v in verts), maxx=max(v[0] for v in verts),
                minz=min(v[2] for v in verts), maxz=max(v[2] for v in verts))
    return dict(pos=verts, nor=normals, tri=tris_idx, ring=ring, info=info)


def save_binary(models):
    with open(OUT, 'wb') as f:
        f.write(b'HND1')
        f.write(struct.pack('<i', len(models)))
        for shape in SHAPES:
            m = models[shape]
            verts = m['pos']; norms = m['nor']; idx = m['tri']
            f.write(struct.pack('<i', len(verts)))
            f.write(struct.pack('<i', len(idx) // 3))
            wx, wz = m['ring'][0], m['ring'][1]
            f.write(struct.pack('<fff', wx, wz, 0.0))  # bilek yarı ölçüleri, ayrılmış
            for v in verts: f.write(struct.pack('<fff', *v))
            for n in norms: f.write(struct.pack('<fff', *n))
            for i in idx: f.write(struct.pack('<H', i))


def make_preview(models):
    clear()
    scene = bpy.context.scene
    mat = bpy.data.materials.new('Skin')
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get('Principled BSDF')
    bsdf.inputs['Base Color'].default_value = (0.72, 0.42, 0.25, 1)
    bsdf.inputs['Roughness'].default_value = 0.65
    arm_mat = mat
    # zemin
    bpy.ops.mesh.primitive_plane_add(size=4, location=(0, 0, -0.14))
    ground = bpy.context.object
    gm = bpy.data.materials.new('Ground'); gm.use_nodes = True
    gm.node_tree.nodes.get('Principled BSDF').inputs['Base Color'].default_value = (0.16, 0.18, 0.20, 1)
    ground.data.materials.append(gm)

    def add_obj(mesh, loc, rot=None):
        o = bpy.data.objects.new('p', mesh); bpy.context.collection.objects.link(o)
        o.location = loc
        if rot: o.rotation_euler = rot
        o.data.materials.append(mat)
        return o

    xs = [-0.30, -0.15, 0.0, 0.15, 0.30]
    right = Vector((0.7071, -0.7071, 0.0))  # kameranın sağ yönü: sıra yatay görünsün
    for i, shape in enumerate(SHAPES):
        m = models[shape]
        me = bpy.data.meshes.new('pv_' + shape)
        me.from_pydata(m['pos'], [], [tuple(m['tri'][k:k + 3]) for k in range(0, len(m['tri']), 3)])
        me.update()
        for p in me.polygons: p.use_smooth = True
        obj = add_obj(me, tuple(right * xs[i]), (math.pi / 2, 0, 0))
        # biçim adı için küçük renkli işaret değil, sadece taban çizgisi
    # kola takılı: Relaxed el + ön kol silindiri (bilek düzleminden +y yönünde)
    m = models['Relaxed']
    me = bpy.data.meshes.new('pv_arm')
    verts = list(m['pos']); faces = [tuple(m['tri'][k:k + 3]) for k in range(0, len(m['tri']), 3)]
    # basit ön kol silindiri (16 kenar), kanonik y ekseni boyunca
    base = len(verts); nseg = 20; r_x = m['ring'][0] * 0.985; r_z = m['ring'][1] * 0.985
    y0, y1 = 0.0, 0.135
    for ring_i in range(2):
        y = y0 if ring_i == 0 else y1
        rr = 1.0 if ring_i == 0 else 1.18
        for j in range(nseg):
            a = 2 * math.pi * j / nseg
            verts.append((math.cos(a) * r_x * rr, y, math.sin(a) * r_z * rr))
    for j in range(nseg):
        j2 = (j + 1) % nseg
        faces.append((base + j, base + nseg + j, base + nseg + j2, base + j2))
    faces.append(tuple(base + nseg + j for j in range(nseg)))
    me.from_pydata(verts, [], faces); me.update()
    for p in me.polygons: p.use_smooth = True
    o = add_obj(me, tuple(right * xs[4]), (math.pi / 2, 0, 0))
    # kamera: oyunun izometrik açısına yakın, hafif tepeden
    cam_data = bpy.data.cameras.new('Cam'); cam = bpy.data.objects.new('Cam', cam_data); bpy.context.collection.objects.link(cam)
    cam_data.type = 'ORTHO'; cam_data.ortho_scale = 0.78
    cam.location = (-0.50, -0.50, 0.32)
    target = Vector((0, 0.0, 0.01))
    cam.rotation_euler = (target - cam.location).to_track_quat('-Z', 'Y').to_euler()
    scene.camera = cam
    # ışık
    ld = bpy.data.lights.new('Sun', 'SUN'); ld.energy = 3.0; lo = bpy.data.objects.new('Sun', ld); bpy.context.collection.objects.link(lo)
    lo.rotation_euler = (math.radians(35), math.radians(10), math.radians(-25))
    ld2 = bpy.data.lights.new('Fill', 'AREA'); ld2.energy = 35; lo2 = bpy.data.objects.new('Fill', ld2); bpy.context.collection.objects.link(lo2)
    lo2.location = (-0.35, -0.40, 0.35); lo2.rotation_euler = (math.radians(45), 0, math.radians(-30)); ld2.size = 0.6
    world = bpy.data.worlds.new('W'); scene.world = world; world.use_nodes = True
    world.node_tree.nodes['Background'].inputs['Color'].default_value = (0.05, 0.06, 0.07, 1)
    scene.render.engine = 'CYCLES'
    scene.cycles.samples = 16
    scene.cycles.device = 'CPU'
    scene.render.resolution_x = 1200; scene.render.resolution_y = 520; scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = 'PNG'
    scene.render.filepath = PREVIEW
    os.makedirs(os.path.dirname(PREVIEW), exist_ok=True)
    bpy.ops.render.render(write_still=True)


def main():
    models = {}
    for shape in SHAPES:
        models[shape] = export_model(shape)
        info = models[shape]['info']
        print('SHAPE', shape, info)
        if info['tris'] < 260 or info['tris'] > 420: raise RuntimeError(shape + ' üçgen sayısı sınır dışı: ' + str(info['tris']))
        if info['comps'] != 1: raise RuntimeError(shape + ' tek parça değil: ' + str(info['comps']))
        if info['nonmanifold'] != 0: raise RuntimeError(shape + ' nonmanifold: ' + str(info['nonmanifold']))
        if not info['ring_ok']: raise RuntimeError(shape + ' sınır halkası tek halka değil')
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    save_binary(models)
    print('YAZILDI', OUT)
    make_preview(models)
    print('ÖNİZLEME', PREVIEW)


if __name__ == '__main__':
    main()
