"""Grand Line - Blender <-> Unity bridge.

Samples the supplied animation presets, retargets them onto the Luffy/Kaido
rigs, authors combat clips, exports FBX for Unity and (optionally) watches the
Blender files so edits re-sync automatically.

Run with Blender in background:
  blender -b -P tools/blender_bridge.py -- --sample
  blender -b -P tools/blender_bridge.py -- --export all
  blender -b -P tools/blender_bridge.py -- --watch
"""
import bpy
import json
import math
import pathlib
import sys
import time
from mathutils import Vector, Quaternion, Matrix

ROOT = pathlib.Path(__file__).resolve().parent.parent
PRESET = ROOT / 'blender presets'
BLEND = ROOT / 'Blender'
ART = ROOT / 'UnityProject' / 'Assets' / 'Resources' / 'Art'
LIBRARY = ROOT / 'mocap-library.json'
STATUS = ROOT / 'blender-bridge.json'

MOCAP_FPS = 24
MOCAP_REST_HIPS_Z = 0.89

# name -> (preset file, description)
MOCAP_SOURCES = {
    'Boxing': ('Rokoko_Free_Mocap_FBX_263/Rokoko Studio (Mocap)/Combat/Boxing_mixamo.fbx', 'Rokoko boxing combination'),
    'BigFrontKick': ('Rokoko_Free_Mocap_FBX_263/Rokoko Studio (Mocap)/Combat/BigFrontKick_mixamo.fbx', 'Rokoko front kick'),
    'ShadowBoxing': ('Rokoko_Free_Mocap_FBX_263/Rokoko Studio (Mocap)/Combat/ShadowBoxing_mixamo.fbx', 'Rokoko shadow boxing'),
    'SwordFight': ('Rokoko_Free_Mocap_FBX_263/Rokoko Studio (Mocap)/Combat/SwordFight_mixamo.fbx', 'Rokoko sword fight'),
    'EnergyBlast': ('Rokoko_Free_Mocap_FBX_263/Rokoko Studio (Mocap)/Magic/GiantEnergyBlast_mixamo.fbx', 'Rokoko giant energy blast'),
    'Winner': ('Rokoko_Free_Mocap_FBX_263/Rokoko Studio (Mocap)/Combat/KnockOut_Winner_mixamo.fbx', 'Rokoko knockout winner'),
    'Loser': ('Rokoko_Free_Mocap_FBX_263/Rokoko Studio (Mocap)/Combat/KnockOut_Loser_mixamo.fbx', 'Rokoko knockout loser'),
    'HulkTransform': ('Superhero/Superhero/HulkTransformation_mixamo.fbx', 'Superhero hulk transformation'),
    'HeroLanding': ('Superhero/Superhero/SuperHeroLanding_Takeoff_mixamo.fbx', 'Superhero landing'),
    'Kata': ('MARTIAL-ARTS-MOCAP/MARTIAL-ARTS-MOCAP/MartialArtsKata_MIXAMO_769.fbx', 'Martial arts kata'),
    'BattleTaunt': ('MARTIAL-ARTS-MOCAP/MARTIAL-ARTS-MOCAP/BattleTaunts_WithSword_MIXAMO_769.fbx', 'Battle taunt'),
}

# clip -> (mocap source, first frame, last frame, authored frames)
LUFFY_CLIPS = {
    'Punch': ('Boxing', 52, 76, 24),
    'Combo': ('Boxing', 132, 157, 25),
    'Heavy': ('BigFrontKick', 76, 104, 26),
    'Gatling': ('ShadowBoxing', 138, 202, 60),
    'Special': ('EnergyBlast', 92, 186, 40),
    'Finisher': ('EnergyBlast', 92, 208, 63),
    'Roar': ('HulkTransform', 78, 206, 45),
    'Down': ('Loser', 190, 246, 45),
    'Intro': ('HeroLanding', 44, 168, 60),
    'Victory': ('Winner', 18, 92, 60),
    'Taunt': ('BattleTaunt', 135, 166, 30),
}
KAIDO_CLIPS = {
    'Punch': ('Boxing', 52, 76, 24),
    'Combo': ('SwordFight', 145, 180, 35),
    'Heavy': ('SwordFight', 145, 180, 35),
    'Gatling': ('SwordFight', 145, 220, 60),
    'Special': ('EnergyBlast', 92, 186, 40),
    'Finisher': ('EnergyBlast', 92, 208, 63),
    'Roar': ('HulkTransform', 78, 206, 45),
    'Down': ('Loser', 190, 246, 45),
    'Intro': ('HeroLanding', 44, 168, 60),
    'Victory': ('Winner', 18, 92, 60),
    'Taunt': ('BattleTaunt', 135, 166, 30),
}


def vec(v):
    return [round(float(v.x), 5), round(float(v.y), 5), round(float(v.z), 5)]


def direction(a, b):
    d = b - a
    if d.length < 1e-8:
        return [0.0, 0.0, 1.0]
    d.normalize()
    return vec(d)


def find_armature():
    for o in bpy.data.objects:
        if o.type == 'ARMATURE' and any('mixamorig' in b.name for b in o.data.bones):
            return o
    raise RuntimeError('No mixamo armature found')


def sample_mocap(path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=str(path))
    arm = find_armature()
    sc = bpy.context.scene
    frames = []
    for f in range(1, 251):
        sc.frame_set(f)
        bpy.context.view_layer.update()

        def h(name):
            b = arm.pose.bones.get(name)
            return (arm.matrix_world @ b.head) if b else Vector()

        hip = h('mixamorig:Hips')
        head = h('mixamorig:Head')
        ls, rs = h('mixamorig:LeftShoulder'), h('mixamorig:RightShoulder')
        la, ra = h('mixamorig:LeftArm'), h('mixamorig:RightArm')
        le, re = h('mixamorig:LeftForeArm'), h('mixamorig:RightForeArm')
        lh, rh = h('mixamorig:LeftHand'), h('mixamorig:RightHand')
        lm = h('mixamorig:LeftHandMiddle1')
        rm = h('mixamorig:RightHandMiddle1')
        lu, ru = h('mixamorig:LeftUpLeg'), h('mixamorig:RightUpLeg')
        lk, rk = h('mixamorig:LeftLeg'), h('mixamorig:RightLeg')
        lf, rf = h('mixamorig:LeftFoot'), h('mixamorig:RightFoot')
        lt, rt = h('mixamorig:LeftToeBase'), h('mixamorig:RightToeBase')
        chest = (ls - rs)
        if chest.length < 1e-6:
            chest = Vector((1, 0, 0))
        chest.normalize()
        frames.append([
            f,
            vec(hip), vec(head), vec(chest),
            direction(la, le), direction(le, lh), direction(lh, lm),
            direction(ra, re), direction(re, rh), direction(rh, rm),
            direction(lu, lk), direction(lk, lf), vec(lf), direction(lf, lt),
            direction(ru, rk), direction(rk, rf), vec(rf), direction(rf, rt),
        ])
    return {'fps': MOCAP_FPS, 'frames': frames}


def sample_all():
    data = {'version': 1, 'sampledAt': time.strftime('%Y-%m-%dT%H:%M:%S'), 'clips': {}}
    for name, (rel, desc) in MOCAP_SOURCES.items():
        path = PRESET / rel
        if not path.is_file():
            print('BRIDGE skip missing preset', path, flush=True)
            continue
        print('BRIDGE sampling', name, flush=True)
        row = sample_mocap(path)
        row['source'] = rel
        row['description'] = desc
        data['clips'][name] = row
    LIBRARY.write_text(json.dumps(data, separators=(',', ':')))
    print('BRIDGE sampled', len(data['clips']), 'clips ->', LIBRARY, flush=True)


def interp_row(rows, f):
    lo = max(1, min(250, int(math.floor(f))))
    hi = max(1, min(250, lo + 1))
    t = max(0.0, min(1.0, f - lo))
    a, b = rows[lo - 1], rows[hi - 1]
    out = []
    for i, (x, y) in enumerate(zip(a, b)):
        if i in (0,):
            out.append(x)
        elif i in (1, 2, 3, 12, 15, 16):
            out.append([x[j] + (y[j] - x[j]) * t for j in range(3)])
        else:
            v = Vector((x[0] + (y[0] - x[0]) * t,
                        x[1] + (y[1] - x[1]) * t,
                        x[2] + (y[2] - x[2]) * t))
            if v.length > 1e-8:
                v.normalize()
            out.append(vec(v))
    return out


def aim(rig, name, target):
    p = rig.pose.bones.get(name)
    if not p:
        return
    bpy.context.view_layer.update()
    current = (p.matrix.to_3x3() @ Vector((0, 1, 0))).normalized()
    t = Vector(target)
    if t.length < 1e-8:
        return
    t.normalize()
    q = current.rotation_difference(t)
    mat = q.to_matrix().to_4x4() @ p.matrix
    mat.translation = p.matrix.translation
    p.matrix = mat
    bpy.context.view_layer.update()


def aim_weight(rig, name, target, weight):
    p = rig.pose.bones.get(name)
    if not p:
        return
    bpy.context.view_layer.update()
    current = (p.matrix.to_3x3() @ Vector((0, 1, 0))).normalized()
    t = Vector(target)
    if t.length < 1e-8:
        return
    t.normalize()
    q = Quaternion().slerp(current.rotation_difference(t), max(0.0, min(1.0, weight)))
    mat = q.to_matrix().to_4x4() @ p.matrix
    mat.translation = p.matrix.translation
    p.matrix = mat
    bpy.context.view_layer.update()


def rotate_world(rig, name, axis, angle):
    p = rig.pose.bones.get(name)
    if not p or abs(angle) < 1e-6:
        return
    bpy.context.view_layer.update()
    head = p.matrix.translation.copy()
    rot = Matrix.Rotation(angle, 4, axis)
    mat = Matrix.Translation(head) @ rot @ Matrix.Translation(-head) @ p.matrix
    p.matrix = mat
    bpy.context.view_layer.update()


def reset(rig):
    for p in rig.pose.bones:
        p.rotation_mode = 'QUATERNION'
        p.rotation_quaternion = Quaternion()
        p.location = (0, 0, 0)
        p.scale = (1, 1, 1)
    bpy.context.view_layer.update()


def rest_metrics(rig, label):
    reset(rig)
    b = rig.pose.bones
    hip_z = b['Bip001 Pelvis'].head.z
    head_z = b['Bip001 Head'].head.z
    ankle_z = b['BN_Cal_L07'].head.z if label == 'Luffy' else b['Bip001 L Foot'].head.z
    return {'hipZ': hip_z, 'headZ': head_z, 'ankleZ': ankle_z,
            'scale': (head_z - hip_z) / (1.539 - MOCAP_REST_HIPS_Z)}


def apply_pose(rig, label, row, metrics, ref_hip):
    (_, hip, head, chest,
     aL, fL, hL, aR, fR, hR,
     tL, kL, footL, ftL,
     tR, kR, footR, ftR) = row
    reset(rig)
    scale = metrics['scale']

    # In-place root: keep weight shifts but remove the traveling root motion.
    root = rig.pose.bones.get('Bip001')
    if root:
        dx = max(-0.14, min(0.14, (hip[0] - ref_hip[0]) * scale * 0.35))
        dy = max(-0.14, min(0.14, (hip[1] - ref_hip[1]) * scale * 0.35))
        dz = max(-0.55, min(0.22, (hip[2] - MOCAP_REST_HIPS_Z) * scale))
        mat = root.matrix.copy()
        mat.translation.x += dx
        mat.translation.y += dy
        mat.translation.z += dz
        root.matrix = mat
        bpy.context.view_layer.update()

    # Torso lean / twist / roll from the mocap chest orientation.
    aim_weight(rig, 'Bip001 Spine1', [head[i] - hip[i] for i in range(3)], 0.55)
    yaw = math.atan2(chest[1], chest[0])
    roll = math.asin(max(-1.0, min(1.0, chest[2])))
    rotate_world(rig, 'Bip001 Spine2', (0, 0, 1), yaw * 0.45)
    rotate_world(rig, 'Bip001 Spine2', (0, 1, 0), roll * 0.35)

    # Arms and hands. Direction retargeting keeps the pose readable even
    # though the Snakeman arms are much longer than the mocap actor's.
    for side, up, fore, hand in (('L', aL, fL, hL), ('R', aR, fR, hR)):
        aim(rig, 'BN_Arm_' + side + '01', up)
        aim(rig, 'BN_Arm_' + side + '04', fore)
        aim(rig, 'BN_Arm_' + side + '07', hand)

    # Legs.
    if label == 'Luffy':
        for side, thigh, calf, foot_dir in (('L', tL, kL, ftL), ('R', tR, kR, ftR)):
            aim(rig, 'BN_Cal_' + side + '01', thigh)
            aim(rig, 'BN_Cal_' + side + '04', calf)
            aim(rig, 'BN_Cal_' + side + '07', foot_dir)
            for helper, deform in (('Thigh', '01'), ('Calf', '04'), ('Foot', '07')):
                h = rig.pose.bones.get('Bip001 ' + side + ' ' + helper)
                d = rig.pose.bones.get('BN_Cal_' + side + deform)
                if h and d:
                    h.matrix = d.matrix @ d.bone.matrix_local.inverted() @ h.bone.matrix_local
                    bpy.context.view_layer.update()
    else:
        # Kaido's digitigrade legs: aim the main chain, leave the horse-link
        # alone so the silhouette keeps its beast shape.
        for side, thigh, calf, foot_dir in (('L', tL, kL, ftL), ('R', tR, kR, ftR)):
            aim(rig, 'Bip001 ' + side + ' Thigh', thigh)
            aim(rig, 'Bip001 ' + side + ' Calf', calf)
            aim(rig, 'Bip001 ' + side + ' Foot', foot_dir)

    # Ground both fighters: sample the mocap ankle height and correct the root
    # only while the mocap foot is planted. This keeps crouches and kicks from
    # sinking the character through the warehouse floor.
    bpy.context.view_layer.update()
    if label == 'Luffy':
        ankle_a = rig.pose.bones['BN_Cal_L07'].head
        ankle_b = rig.pose.bones['BN_Cal_R07'].head
    else:
        ankle_a = rig.pose.bones['Bip001 L Foot'].head
        ankle_b = rig.pose.bones['Bip001 R Foot'].head
    cur_min = min(ankle_a.z, ankle_b.z)
    mocap_min = min(footL[2], footR[2])
    if mocap_min < 0.13 and root:
        shift = metrics['ankleZ'] - cur_min
        if abs(shift) < 0.55:
            mat = root.matrix.copy()
            mat.translation.z += shift
            root.matrix = mat
            bpy.context.view_layer.update()


def key_bones(rig, frame):
    for bone in rig.pose.bones:
        if bone.name.startswith(('BN_', 'Bip001')):
            bone.keyframe_insert('rotation_quaternion', frame=frame)
            bone.keyframe_insert('location', frame=frame)


def author_clip(rig, label, metrics, library, clip_name, mocap_name, first, last, count):
    rows = library['clips'][mocap_name]['frames']
    ref_hip = rows[max(1, int(first)) - 1][1]
    action = bpy.data.actions.new(clip_name)
    action.use_fake_user = True
    rig.animation_data.action = action
    for i in range(count):
        frame = i + 1
        t = i / (count - 1) if count > 1 else 0.0
        mf = first + (last - first) * t
        row = interp_row(rows, mf)
        bpy.context.scene.frame_set(frame)
        apply_pose(rig, label, row, metrics, ref_hip)
        key_bones(rig, frame)
    print('BRIDGE clip %s <- %s[%d-%d] %d frames' % (clip_name, mocap_name, first, last, count), flush=True)
    return action


def open_character(label):
    path = BLEND / (label + '_Combat.blend')
    bpy.ops.wm.open_mainfile(filepath=str(path))
    rig = next(o for o in bpy.data.objects if o.type == 'ARMATURE')
    rig.animation_data_create()
    return rig


def export_character(label):
    library = json.loads(LIBRARY.read_text())
    rig = open_character(label)
    table = LUFFY_CLIPS if label == 'Luffy' else KAIDO_CLIPS
    # Return to a safe action before removing clips that may be assigned.
    idle = bpy.data.actions.get('Idle')
    if idle:
        rig.animation_data.action = idle
    protected = {'Idle', 'Run', 'Guard', 'Hit', 'Gatling'}
    for name in list(table) + ['Gatling']:
        action = bpy.data.actions.get(name)
        if action and name not in ('Idle', 'Run', 'Guard', 'Hit'):
            bpy.data.actions.remove(action)
    metrics = rest_metrics(rig, label)
    for clip_name, (mocap_name, first, last, count) in table.items():
        author_clip(rig, label, metrics, library, clip_name, mocap_name, first, last, count)
    rig.animation_data.action = bpy.data.actions.get('Idle')
    bpy.context.scene.frame_set(1)
    bpy.context.scene.render.fps = 30
    BLEND.mkdir(exist_ok=True)
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND / (label + '_Combat.blend')))
    ART.mkdir(parents=True, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=str(ART / (label + '.fbx')), use_selection=False,
                             object_types={'MESH', 'ARMATURE'}, add_leaf_bones=False,
                             bake_anim=True, bake_anim_use_all_actions=True,
                             bake_anim_use_nla_strips=False, bake_anim_simplify_factor=0.1,
                             axis_forward='-Z', axis_up='Y', path_mode='ABSOLUTE')
    clips = sorted(a.name for a in bpy.data.actions if a.name in set(table) | {'Idle', 'Run', 'Guard', 'Hit'})
    print('BRIDGE exported', label, 'clips', clips, flush=True)
    return {'character': label, 'clips': clips, 'exportedAt': time.strftime('%Y-%m-%dT%H:%M:%S')}


def export_warehouse():
    blend = BLEND / 'Warehouse_Optimized.blend'
    if not blend.is_file():
        raise RuntimeError('Warehouse blend missing: ' + str(blend))
    bpy.ops.wm.open_mainfile(filepath=str(blend))
    bpy.ops.export_scene.fbx(filepath=str(ART / 'Warehouse.fbx'), object_types={'MESH'},
                             bake_anim=False, axis_forward='-Z', axis_up='Y',
                             path_mode='ABSOLUTE')
    print('BRIDGE exported Warehouse', flush=True)
    return {'character': 'Warehouse', 'clips': [], 'exportedAt': time.strftime('%Y-%m-%dT%H:%M:%S')}


def write_status(entries):
    data = {'bridgeVersion': 1,
            'updatedAt': time.strftime('%Y-%m-%dT%H:%M:%S'),
            'exports': entries}
    STATUS.write_text(json.dumps(data, indent=2))
    print('BRIDGE status ->', STATUS, flush=True)


def export(which):
    entries = []
    if which in ('all', 'luffy'):
        entries.append(export_character('Luffy'))
    if which in ('all', 'kaido'):
        entries.append(export_character('Kaido'))
    if which in ('all', 'warehouse'):
        entries.append(export_warehouse())
    write_status(entries)


def watch():
    print('BRIDGE watching Blender/ for changes. Ctrl+C to stop.', flush=True)
    seen = {}
    for p in list(BLEND.glob('*.blend')):
        seen[p.name] = p.stat().st_mtime
    while True:
        time.sleep(2.0)
        changed = []
        for p in list(BLEND.glob('*.blend')):
            mtime = p.stat().st_mtime
            if seen.get(p.name) != mtime:
                seen[p.name] = mtime
                changed.append(p.name)
        try:
            if any('Luffy' in n for n in changed):
                write_status([export_character('Luffy')])
            if any('Kaido' in n for n in changed):
                write_status([export_character('Kaido')])
            if any('Warehouse' in n for n in changed):
                write_status([export_warehouse()])
        except Exception as exc:  # keep the watcher alive for the next save
            print('BRIDGE watch error:', exc, flush=True)


def main():
    argv = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if '--sample' in argv:
        sample_all()
    if '--export' in argv:
        which = argv[argv.index('--export') + 1] if len(argv) > argv.index('--export') + 1 else 'all'
        export(which)
    if '--watch' in argv:
        watch()
    if not any(a in argv for a in ('--sample', '--export', '--watch')):
        print('usage: blender -b -P tools/blender_bridge.py -- --sample | --export all | --watch', flush=True)


if __name__ == '__main__':
    main()
