import bpy,pathlib,json
p=next(pathlib.Path(r'C:\Users\anish\Documents\blender models').glob('*kaido*/*/*.blend'))
bpy.ops.wm.open_mainfile(filepath=str(p))
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
for b in rig.data.bones:
 if 'weapon' in b.name.lower():print(b.name, list(b.head_local),list(b.tail_local),b.parent.name if b.parent else None)
for o in bpy.data.objects:
 if o.type=='MESH' and 'Weapon' in o.name:print(o.name,[g.name for g in o.vertex_groups])
