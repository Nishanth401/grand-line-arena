import bpy,json,pathlib
root=pathlib.Path(r'C:\Users\anish\Documents\ChatGPT\one piece arena')
bpy.ops.wm.open_mainfile(filepath=str(root/'Blender/Warehouse_Optimized.blend'))
rows=[]
for mat in bpy.data.materials:
 if not mat.node_tree:continue
 textures=[n.image.name for n in mat.node_tree.nodes if n.type=='TEX_IMAGE' and n.image]
 rows.append({'material':mat.name,'textures':textures})
(root/'warehouse-materials.json').write_text(json.dumps(rows,indent=2))
print(json.dumps(rows))
