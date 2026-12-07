import bpy,pathlib,json
from mathutils import Vector
SRC=pathlib.Path(r'C:\Users\anish\Documents\blender models')
ROOT=pathlib.Path(r'C:\Users\anish\Documents\ChatGPT\one piece arena')
report=[]
for pattern in ['*luffy*/*/*.blend','abandoned*/source/*.blend','after*/source/*.blend']:
 p=next(SRC.glob(pattern));bpy.ops.wm.open_mainfile(filepath=str(p))
 row={'file':str(p),'objects':[]}
 for o in bpy.context.scene.objects:
  if o.type not in ['MESH','ARMATURE']:continue
  bb=[o.matrix_world@Vector(v) for v in o.bound_box]
  entry={'name':o.name,'type':o.type,'hidden':o.hide_render,'viewportHidden':o.hide_get(),'collections':[(c.name,c.hide_render,c.hide_viewport) for c in o.users_collection],'min':[min(v[i] for v in bb) for i in range(3)],'max':[max(v[i] for v in bb) for i in range(3)]}
  if o.type=='MESH':
   entry['vertices']=len(o.data.vertices);entry['materials']=[m.name for m in o.data.materials if m]
   if 'luffy' in pattern:
    weights={g.name:0 for g in o.vertex_groups}
    for v in o.data.vertices:
     for g in v.groups:weights[o.vertex_groups[g.group].name]+=g.weight
    entry['weights']=sorted(weights.items(),key=lambda v:-v[1])[:20]
  else:
   entry['bones']=[{'name':b.name,'head':list(b.head_local),'tail':list(b.tail_local),'parent':b.parent.name if b.parent else None} for b in o.data.bones if any(s in b.name for s in ['Thigh','Calf','Foot','BN_Cal','Toe'])]
  row['objects'].append(entry)
 report.append(row)
(ROOT/'revision-audit.json').write_text(json.dumps(report,indent=2))
print('REVISION_AUDIT_COMPLETE')
