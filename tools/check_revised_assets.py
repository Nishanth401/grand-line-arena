import bpy,pathlib,json
from mathutils import Vector
ROOT=pathlib.Path(r'C:\Users\anish\Documents\ChatGPT\one piece arena')
report={}
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Blender/Luffy_Combat.blend'))
rig=next(o for o in bpy.data.objects if o.type=='ARMATURE');rig.animation_data.action=bpy.data.actions['Run']
frames=[]
for frame in [1,4,7,10,13,16,19,22,25]:
 bpy.context.scene.frame_set(frame);bpy.context.view_layer.update();deps=bpy.context.evaluated_depsgraph_get()
 obj=bpy.data.objects['11142_04_Body'];evaluated=obj.evaluated_get(deps);mesh=evaluated.to_mesh()
 points=[evaluated.matrix_world@v.co for v in mesh.vertices]
 row={'frame':frame,'minZ':min(p.z for p in points),'feet':{}}
 for s in ['L','R']:
  deform=rig.pose.bones['BN_Cal_'+s+'07'];helper=rig.pose.bones['Bip001 '+s+' Foot']
  row['feet'][s]={'ankle':list(deform.head),'helperGap':(helper.head-deform.head).length}
 evaluated.to_mesh_clear();frames.append(row)
report['locomotion']=frames
bpy.ops.wm.open_mainfile(filepath=str(ROOT/'Blender/Warehouse_Optimized.blend'))
report['arena']=[]
for o in bpy.context.scene.objects:
 if o.type!='MESH':continue
 points=[o.matrix_world@Vector(v) for v in o.bound_box]
 if o.name in ['Plane','Plane.002','Cube']:
  report['arena'].append({'name':o.name,'min':[min(p[i] for p in points) for i in range(3)],'max':[max(p[i] for p in points) for i in range(3)],'uv':[{'name':u.name,'active':u.active_render} for u in o.data.uv_layers]})
for m in bpy.data.materials:
 if m.name=='sol':
  report['floorNodes']=[{'name':n.name,'type':n.type,'image':n.image.name if n.type=='TEX_IMAGE' and n.image else '', 'uv':n.uv_map if n.type=='UVMAP' else ''} for n in m.node_tree.nodes]
(ROOT/'revision-validation.json').write_text(json.dumps(report,indent=2))
print(json.dumps(report))
