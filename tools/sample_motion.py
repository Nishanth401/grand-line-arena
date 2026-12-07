import bpy,json,pathlib
from mathutils import Vector
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=r'C:\Users\anish\Documents\blender models\rapid-punching-animation\source\PunchingPunching.fbx')
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE' and 'Shoulder_L' in o.pose.bones)
data=[]
for f in range(2,139,2):
 bpy.context.scene.frame_set(f)
 row={'frame':f}
 for s in ['L','R']:
  for b in ['Shoulder','Elbow','Wrist']:
   row[b+'_'+s]=list(rig.matrix_world@rig.pose.bones[b+'_'+s].head)
 data.append(row)
pathlib.Path('motion-samples.json').write_text(json.dumps(data))
print(rig.name, data[0], data[20])
