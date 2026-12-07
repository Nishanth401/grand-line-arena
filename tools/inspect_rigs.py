import bpy,pathlib,json
s=pathlib.Path(r'C:\Users\anish\Documents\blender models')
rows=[]
for p in list(s.glob('*luffy*/*/*.blend'))+list(s.glob('*kaido*/*/*.blend'))+list(s.glob('rapid*/source/*.fbx')):
 if p.suffix=='.blend': bpy.ops.wm.open_mainfile(filepath=str(p))
 else:
  bpy.ops.wm.read_factory_settings(use_empty=True); bpy.ops.import_scene.fbx(filepath=str(p))
 row={'file':p.name,'rigs':[],'meshes':[]}
 for o in bpy.context.scene.objects:
  if o.type=='MESH': row['meshes'].append({'name':o.name,'hidden':o.hide_render,'hide':o.hide_viewport})
  if o.type!='ARMATURE':continue
  bones=[]
  for b in o.data.bones:
   if (b.name.startswith('BN_Arm') or b.name.startswith('Bip001') or b.name in ['Shoulder_L','Elbow_L','Wrist_L','Shoulder_R','Elbow_R','Wrist_R','Root_M','Chest_M']):
    bones.append({'name':b.name,'head':list(b.head_local),'tail':list(b.tail_local),'parent':b.parent.name if b.parent else None})
  row['rigs'].append({'name':o.name,'scale':list(o.scale),'bones':bones,'action':o.animation_data.action.name if o.animation_data and o.animation_data.action else None})
 rows.append(row)
pathlib.Path('rig-details.json').write_text(json.dumps(rows,indent=2))
