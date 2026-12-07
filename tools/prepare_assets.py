"""Non-destructive Blender -> Unity conversion, motion retargeting and clip authoring."""
import bpy, pathlib, shutil, math, json
from mathutils import Vector, Quaternion, Matrix
ROOT=pathlib.Path(r'C:\Users\anish\Documents\ChatGPT\one piece arena')
SRC=pathlib.Path(r'C:\Users\anish\Documents\blender models')
DST=ROOT/'UnityProject/Assets/Resources/Art'
DST.mkdir(parents=True,exist_ok=True)
(ROOT/'Blender').mkdir(exist_ok=True)
samples=json.loads((ROOT/'motion-samples.json').read_text())
manifest=[]
def fix_images(folder):
 for im in bpy.data.images:
  found=folder/im.name
  if not found.is_file(): found=folder/pathlib.Path(im.filepath.replace('\\','/')).name
  if not found.is_file(): found=next(folder.glob(im.name+'.*'),found)
  if found.is_file():
   target=DST/'Textures'/found.name; target.parent.mkdir(exist_ok=True)
   shutil.copy2(found,target); im.filepath=str(target)
def aim(rig,name,direction):
 p=rig.pose.bones.get(name)
 if not p:return
 bpy.context.view_layer.update()
 current=p.matrix.to_3x3()@Vector((0,1,0))
 q=current.normalized().rotation_difference(Vector(direction).normalized())
 mat=q.to_matrix().to_4x4()@p.matrix
 mat.translation=p.matrix.translation
 p.matrix=mat
 bpy.context.view_layer.update()
def reset(rig):
 for p in rig.pose.bones:
  p.rotation_mode='QUATERNION';p.rotation_quaternion=Quaternion();p.location=(0,0,0);p.scale=(1,1,1)
def bend(rig,name,axis,angle):
 p=rig.pose.bones.get(name)
 if p:p.rotation_quaternion=Quaternion(Vector(axis),angle)
def luffy_stride(rig,t):
 # The mesh uses segmented BN_Cal chains, not the parallel Bip001 helper legs.
 # Solve the ankle path in armature space so bone-local roll cannot twist the knees.
 root=rig.pose.bones['Bip001'];bpy.context.view_layer.update()
 mat=root.matrix.copy();mat.translation.z-=.15+.025*math.cos(t*math.tau*2);root.matrix=mat
 bpy.context.view_layer.update()
 for side,offset in [('L',0),('R',.5)]:
  phase=(t+offset)%1
  if phase<.5:
   y=-.48+1.92*phase;lift=0;pitch=0
  else:
   u=(phase-.5)*2;y=.48-.96*(u*u*(3-2*u));lift=.22*math.sin(u*math.pi);pitch=.18*math.sin(u*math.pi)
  a=rig.pose.bones['BN_Cal_'+side+'01'];b=rig.pose.bones['BN_Cal_'+side+'04'];c=rig.pose.bones['BN_Cal_'+side+'07']
  hip=a.head.copy();target=Vector((.24 if side=='L' else -.24,y,.142+lift))
  l1=(b.bone.head_local-a.bone.head_local).length;l2=(c.bone.head_local-b.bone.head_local).length
  delta=target-hip;distance=min(delta.length,l1+l2-.003);direction=delta.normalized()
  pole=Vector((0,-1,0));pole=(pole-direction*pole.dot(direction)).normalized()
  along=(l1*l1-l2*l2+distance*distance)/(2*distance)
  knee=hip+direction*along+pole*math.sqrt(max(0,l1*l1-along*along))
  aim(rig,a.name,knee-hip);aim(rig,b.name,target-b.head)
  foot=Quaternion(Vector((1,0,0)),pitch).to_matrix().to_4x4()@c.bone.matrix_local
  foot.translation=c.head;c.matrix=foot;bpy.context.view_layer.update()
  # Socks, shorts, toes and sandals also use the helper chain: follow the deformation.
  for helper,deform in [('Thigh','01'),('Calf','04'),('Foot','07')]:
   h=rig.pose.bones['Bip001 '+side+' '+helper];d=rig.pose.bones['BN_Cal_'+side+deform]
   h.matrix=d.matrix@d.bone.matrix_local.inverted()@h.bone.matrix_local
   bpy.context.view_layer.update()
for label,pattern in [('Luffy','*luffy*/*/*.blend'),('Kaido','*kaido*/*/*.blend')]:
 p=next(SRC.glob(pattern));bpy.ops.wm.open_mainfile(filepath=str(p));fix_images(p.parent)
 for o in list(bpy.data.objects):
  if o.type not in {'MESH','ARMATURE'} or (label=='Luffy' and 'Weapon' in o.name) or (label=='Kaido' and o.name=='15130_01_Weapon'):
   bpy.data.objects.remove(o,do_unlink=True)
 rig=next(o for o in bpy.data.objects if o.type=='ARMATURE')
 if label=='Kaido':
  # The supplied club is weighted to a root-level prop bone. Attach it to the hand.
  bpy.context.view_layer.objects.active=rig;rig.select_set(True)
  bpy.ops.object.mode_set(mode='EDIT')
  weapon=rig.data.edit_bones.get('B_weapon_01');hand=rig.data.edit_bones.get('BN_Arm_R07')
  delta=hand.head-weapon.head
  weapon.head+=delta;weapon.tail+=delta;weapon.parent=hand
  bpy.ops.object.mode_set(mode='OBJECT')
  for v in bpy.data.objects['15130_Weapon'].data.vertices:v.co+=delta
 rig.animation_data_create()
 for a in list(bpy.data.actions):bpy.data.actions.remove(a)
 for name,count in [('Idle',60),('Run',25),('Punch',18),('Heavy',36),('Gatling',69),('Guard',30),('Hit',20),('Down',45)]:
  action=bpy.data.actions.new(name);rig.animation_data.action=action;action.use_fake_user=True
  for f in range(1,count+1):
   bpy.context.scene.frame_set(f);reset(rig);t=(f-1)/(count-1);wave=math.sin(t*math.tau)
   strike=math.sin(math.pi*min(1,max(0,(t-.15)/.55)))**2
   for side,sign in [('L',1),('R',-1)]:
    upper=Vector((sign*.38,-.55,-.7)); fore=Vector((-sign*.2,-.55,.8))
    if name=='Gatling':
     s=samples[f-1];upper=Vector(s['Elbow_'+side])-Vector(s['Shoulder_'+side]);fore=Vector(s['Wrist_'+side])-Vector(s['Elbow_'+side])
    elif name in ['Punch','Heavy']:
     hit=strike if side=='R' or name=='Heavy' else strike*.15
     upper=upper.lerp(Vector((sign*.08,-1,.1)),hit);fore=fore.lerp(Vector((0,-1,0)),hit)
    elif name=='Guard':upper=Vector((sign*.25,-.5,-.3));fore=Vector((-sign*.3,-.2,1))
    elif name=='Run':upper=Vector((sign*.3,-wave*sign*.7,-.9));fore=Vector((0,-.5,.6))
    elif name=='Down':upper=Vector((sign*.8,.2,-.4));fore=Vector((sign*.3,0,-1))
    if label=='Kaido' and side=='R' and name in ['Heavy','Punch']:
     upper=Vector((-.3,.1,1)).lerp(Vector((-.15,-1,-.15)),strike)
     fore=Vector((0,.4,1)).lerp(Vector((0,-1,-.35)),strike)
    aim(rig,'BN_Arm_'+side+'01',upper);aim(rig,'BN_Arm_'+side+'04',fore)
    if name=='Run' and label!='Luffy':
     bend(rig,'Bip001 '+side+' Thigh',(1,0,0),wave*sign*.55)
     bend(rig,'Bip001 '+side+' Calf',(1,0,0),max(0,-wave*sign)*.8)
   bend(rig,'Bip001 Spine',(0,1,0),(-.18*strike if name in ['Punch','Heavy'] else .035*wave))
   if name=='Hit':bend(rig,'Bip001 Spine',(1,0,0),-.28*math.sin(t*math.pi))
   if name=='Down':bend(rig,'Bip001',(1,0,0),-1.35*min(1,t*1.8))
   pelvis=rig.pose.bones.get('Bip001 Pelvis')
   if pelvis and name!='Run':pelvis.location.z=.015*wave
   if name=='Run' and label=='Luffy':luffy_stride(rig,t)
   for bone in rig.pose.bones:
    if bone.name.startswith(('BN_Arm','BN_Cal','Bip001')):
     bone.keyframe_insert('rotation_quaternion',frame=f);bone.keyframe_insert('location',frame=f)
  manifest.append({'character':label,'clip':name,'frames':count,'source':'retargeted supplied PunchingPunching.fbx' if name=='Gatling' else 'authored in Blender'})
 rig.animation_data.action=bpy.data.actions.get('Idle');bpy.context.scene.frame_set(1)
 bpy.context.scene.render.fps=30
 bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Blender'/f'{label}_Combat.blend'))
 bpy.ops.export_scene.fbx(filepath=str(DST/f'{label}.fbx'),use_selection=False,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=True,bake_anim_use_all_actions=True,bake_anim_use_nla_strips=False,bake_anim_simplify_factor=0.1,axis_forward='-Z',axis_up='Y',path_mode='ABSOLUTE')
 print('EXPORTED',label,flush=True)
# Export the supplied warehouse as the actual battlefield, including its authored floor.
p=next(SRC.glob('abandoned*/source/*.blend'));bpy.ops.wm.open_mainfile(filepath=str(p));fix_images(p.parent.parent/'textures')
center=Vector((.665,1.42,-.83564627));scale=10
for o in list(bpy.data.objects):
 keep=o.type=='MESH' and not o.hide_render
 if keep:
  bb=[o.matrix_world@Vector(v) for v in o.bound_box]
  keep=all(-4.2<v.x<5.5 and -.3<v.y<3.8 and -1<v.z<1.3 for v in bb)
  # An open roof lets the arena camera follow combat; preserve the walls and beams.
  if any('toiture-tole' in m.name for m in o.data.materials if m):keep=False
  if any(m.name in ['chaise','palette','palette.001'] for m in o.data.materials if m):
   midpoint=(sum(bb,Vector())/8-center)*scale
   if Vector((midpoint.x,midpoint.y)).length<17:keep=False
 if not keep:bpy.data.objects.remove(o,do_unlink=True)
for o in list(bpy.context.scene.objects):
 if o.type!='MESH':continue
 # Bake modifiers and transforms, then normalize floor elevation and meters explicitly.
 deps=bpy.context.evaluated_depsgraph_get();mesh=bpy.data.meshes.new_from_object(o.evaluated_get(deps),depsgraph=deps)
 matrix=o.matrix_world.copy();o.modifiers.clear();o.data=mesh
 for v in mesh.vertices:v.co=(matrix@v.co-center)*scale
 o.parent=None;o.matrix_world=Matrix.Identity(4)
bpy.ops.export_scene.fbx(filepath=str(DST/'Warehouse.fbx'),object_types={'MESH'},bake_anim=False,axis_forward='-Z',axis_up='Y',path_mode='ABSOLUTE')
bpy.ops.wm.save_as_mainfile(filepath=str(ROOT/'Blender'/'Warehouse_Optimized.blend'))
(ROOT/'animation-manifest.json').write_text(json.dumps(manifest,indent=2))
stream=ROOT/'UnityProject/Assets/StreamingAssets';stream.mkdir(exist_ok=True)
for p in SRC.glob('*.mp4'):shutil.copy2(p,stream/p.name)
print('PREPARATION_COMPLETE',flush=True)
