import bpy, json, pathlib
from mathutils import Vector
src=pathlib.Path(r'C:\Users\anish\Documents\blender models')
out=pathlib.Path(r'C:\Users\anish\Documents\ChatGPT\one piece arena')
report=[]
files=list(src.glob('*luffy*/*/*.blend'))+list(src.glob('*kaido*/*/*.blend'))+list(src.glob('abandoned*/source/*.blend'))+list(src.glob('rapid*/source/*.fbx'))
for p in files:
    if p.suffix=='.blend': bpy.ops.wm.open_mainfile(filepath=str(p))
    else:
        bpy.ops.wm.read_factory_settings(use_empty=True)
        bpy.ops.import_scene.fbx(filepath=str(p))
    item={'file':str(p),'objects':[],'actions':[{'name':a.name,'range':list(a.frame_range)} for a in bpy.data.actions]}
    for o in bpy.context.scene.objects:
        if o.type not in {'MESH','ARMATURE'}: continue
        corners=[o.matrix_world@Vector(v) for v in o.bound_box]
        row={'name':o.name,'type':o.type,'location':list(o.location),'rotation':list(o.rotation_euler),'scale':list(o.scale),'min':[min(v[i] for v in corners) for i in range(3)],'max':[max(v[i] for v in corners) for i in range(3)]}
        if o.type=='ARMATURE': row['bones']=[b.name for b in o.data.bones]
        else: row.update(vertices=len(o.data.vertices),materials=[m.name for m in o.data.materials if m],groups=[g.name for g in o.vertex_groups][:15])
        item['objects'].append(row)
    item['images']=[{'name':i.name,'path':i.filepath} for i in bpy.data.images]
    report.append(item)
(out/'asset-audit.json').write_text(json.dumps(report,indent=2))
print('AUDIT_COMPLETE')
