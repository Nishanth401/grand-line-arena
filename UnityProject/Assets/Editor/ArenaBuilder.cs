using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using GrandLine;

public static class ArenaBuilder {
 public static readonly string[] FighterClips = {
  "Idle","Run","Punch","Combo","Heavy","Gatling","Special","Finisher",
  "Guard","Hit","Down","Roar","Intro","Victory","Taunt"
 };
 public static readonly string[] LoopClips = { "Idle","Run","Guard" };

 [MenuItem("Grand Line/Prepare Scene and Assets")]
 public static void Prepare() {
  EnsureSharedAssets();
  TuneTextures();
  SyncAssets();
  var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
  new GameObject("Grand Line Arena").AddComponent<ArenaGame>();
  EditorSceneManager.SaveScene(scene,"Assets/Scenes/Rooftop.unity");
  EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/Rooftop.unity",true)};
  PlayerSettings.companyName="Grand Line Fan Project";
  PlayerSettings.productName="Grand Line - Warehouse Showdown";
  PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;
  PlayerSettings.fullScreenMode=FullScreenMode.Windowed;PlayerSettings.runInBackground=true;
  PlayerSettings.resizableWindow=true;PlayerSettings.colorSpace=ColorSpace.Linear;
  QualitySettings.shadows=ShadowQuality.All;QualitySettings.shadowDistance=55;QualitySettings.antiAliasing=4;
  AssetDatabase.SaveAssets();
  Debug.Log("ARENA_PREPARE_COMPLETE");
 }

 // Re-imports the Blender exports and rebuilds prefabs/materials without
 // touching the scene. The Blender bridge calls this automatically when an
 // FBX export lands, so editing a .blend and saving is enough to update Unity.
 [MenuItem("Grand Line/Sync Blender Assets")]
 public static void SyncAssets() {
  Directory.CreateDirectory("Assets/Resources/Fighters");
  Directory.CreateDirectory("Assets/Resources/Environment");
  Directory.CreateDirectory("Assets/Materials");
  Directory.CreateDirectory("Assets/Scenes");
  Directory.CreateDirectory("Assets/Resources/VFX");
  AssetDatabase.Refresh();
  EnsureSharedAssets();
  TuneTextures();
  foreach(string name in new[]{"Luffy","Kaido","Warehouse"}) {
   ConfigureModel(name);
   BuildPrefab(name);
  }
  AssetDatabase.SaveAssets();
  Validate();
  Debug.Log("ARENA_SYNC_COMPLETE");
 }

 static void EnsureSharedAssets() {
  if(!Resources.Load<Material>("VFX/Video"))
   AssetDatabase.CreateAsset(new Material(Shader.Find("Arena/VideoAdditive")),"Assets/Resources/VFX/Video.mat");
  if(!Resources.Load<Material>("VFX/Stone")) {
   var stone=new Material(Shader.Find("Arena/Stone"));stone.color=new Color(.24f,.28f,.34f);
   AssetDatabase.CreateAsset(stone,"Assets/Resources/VFX/Stone.mat");
  }
  if(!Resources.Load<Material>("VFX/Glow")) {
   var glow=new Material(Shader.Find("Arena/Glow"));
   if(!glow.shader||glow.shader.name!="Arena/Glow")glow=new Material(Shader.Find("Sprites/Default"));
   AssetDatabase.CreateAsset(glow,"Assets/Resources/VFX/Glow.mat");
  }
  if(!Resources.Load<Material>("VFX/DaySky")) {
   var sky=new Material(Shader.Find("Skybox/Procedural"));
   sky.SetFloat("_Exposure",1.1f);sky.SetFloat("_AtmosphereThickness",.8f);
   sky.SetColor("_SkyTint",new Color(.45f,.50f,.58f));
   sky.SetColor("_GroundColor",new Color(.35f,.37f,.40f));
   AssetDatabase.CreateAsset(sky,"Assets/Resources/VFX/DaySky.mat");
  }
 }

 static void TuneTextures() {
  foreach(string path in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Art/Textures"}).Select(AssetDatabase.GUIDToAssetPath)) {
   var importer=AssetImporter.GetAtPath(path) as TextureImporter;
   if(importer==null)continue;
   importer.maxTextureSize=Path.GetFileName(path)=="sol-bake.png"?4096:2048;
   importer.textureCompression=TextureImporterCompression.Compressed;
   importer.SaveAndReimport();
  }
 }

 static void ConfigureModel(string name) {
  string path="Assets/Resources/Art/"+name+".fbx";
  var imp=AssetImporter.GetAtPath(path) as ModelImporter;
  if(imp==null)throw new Exception("Missing Blender export "+path);
  bool rig=name!="Warehouse";
  imp.animationType=rig?ModelImporterAnimationType.Legacy:ModelImporterAnimationType.None;
  imp.importAnimation=rig;imp.materialImportMode=ModelImporterMaterialImportMode.ImportStandard;
  imp.isReadable=true;imp.importCameras=false;imp.importLights=false;
  if(rig) {
   var clips=imp.defaultClipAnimations;
   foreach(var clip in clips) {
    string simple=clip.name.Split('|').Last();
    clip.name=simple;
    bool loop=LoopClips.Contains(simple);
    clip.loopTime=loop;clip.wrapMode=loop?WrapMode.Loop:WrapMode.ClampForever;
   }
   imp.clipAnimations=clips;
  }
  imp.SaveAndReimport();
 }

 static void BuildPrefab(string name) {
  string path="Assets/Resources/Art/"+name+".fbx";
  var model=AssetDatabase.LoadAssetAtPath<GameObject>(path);
  var obj=UnityEngine.Object.Instantiate(model);obj.name=name;
  foreach(var renderer in obj.GetComponentsInChildren<Renderer>()) {
   var materials=renderer.sharedMaterials;
   for(int i=0;i<materials.Length;i++) {
    string matName=materials[i]?materials[i].name:"Missing";
    string key=matName.Replace(" (Instance)","");
    string matPath="Assets/Materials/"+name+"_"+key.Replace('/','_')+".mat";
    Material mat=AssetDatabase.LoadAssetAtPath<Material>(matPath);
    bool isNew=!mat;
    if(!mat)mat=new Material(Shader.Find(name=="Warehouse"?"Standard":"Arena/Toon"));
    bool outline=key=="Outline";
    mat.shader=Shader.Find(outline?"Unlit/Color":name=="Warehouse"?"Standard":"Arena/Toon");
    mat.color=outline?new Color(.015f,.012f,.025f):name=="Warehouse"?new Color(.85f,.85f,.85f):Color.white;
    string textureName=key=="11441_U"?"11142_Steam":key;
    string texturePath=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Art/Textures"})
     .Select(AssetDatabase.GUIDToAssetPath)
     .FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p).Equals(textureName,StringComparison.OrdinalIgnoreCase));
    if(texturePath==null && name=="Warehouse")
     texturePath=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Art/Textures"})
      .Select(AssetDatabase.GUIDToAssetPath)
      .FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p).StartsWith(textureName,StringComparison.OrdinalIgnoreCase));
    if(name=="Warehouse") {
     string manifest=File.ReadAllText("../warehouse-materials.json");
     var map=JsonUtility.FromJson<MaterialMap>("{\"items\":"+manifest+"}");
     var row=map.items.FirstOrDefault(m=>m.material==key);
     if(row!=null)foreach(string candidate in row.textures.Reverse()) {
      if(candidate.Contains("SPEC")||candidate.Contains("NRML")||candidate.Contains("_spec"))continue;
      var match=AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/Art/Textures"})
       .Select(AssetDatabase.GUIDToAssetPath)
       .FirstOrDefault(p=>Path.GetFileNameWithoutExtension(p)==Path.GetFileNameWithoutExtension(candidate));
      if(match!=null){texturePath=match;break;}
     }
    }
    if(texturePath!=null)mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
    if(name=="Warehouse")mat.SetFloat("_Glossiness",.1f);
    if(isNew)AssetDatabase.CreateAsset(mat,matPath);else EditorUtility.SetDirty(mat);
    materials[i]=mat;
   }
   renderer.sharedMaterials=materials;
   renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.On;
  }
  if(name!="Warehouse") {
   var anim=obj.GetComponent<Animation>();
   if(!anim)anim=obj.AddComponent<Animation>();
   foreach(var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__"))) {
    string simple=clip.name.Split('|').Last();
    anim.AddClip(clip,simple);
   }
   anim.playAutomatically=false;anim.cullingType=AnimationCullingType.AlwaysAnimate;
   obj.transform.localScale=Vector3.one*(name=="Kaido"?.8f:1.15f);
  }
  PrefabUtility.SaveAsPrefabAsset(obj,"Assets/Resources/"+(name=="Warehouse"?"Environment/":"Fighters/")+name+".prefab");
  UnityEngine.Object.DestroyImmediate(obj);
 }

 [Serializable]class MaterialMap{public MaterialEntry[] items;}
 [Serializable]class MaterialEntry{public string material;public string[] textures;}

 [MenuItem("Grand Line/Build Windows Game")]
 public static void Build() {
  Prepare();
  string output=Path.GetFullPath("../Build/GrandLineArena.exe");
  Directory.CreateDirectory(Path.GetDirectoryName(output));
  var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
   scenes=new[]{"Assets/Scenes/Rooftop.unity"},locationPathName=output,
   target=BuildTarget.StandaloneWindows64,options=BuildOptions.None
  });
  if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);
  Debug.Log("ARENA_BUILD_SUCCESS "+output);
 }

 public static void Validate() {
  Require(CombatRules.Damage(100,false,true)==0,"Dodge immunity");
  Require(Mathf.Approximately(CombatRules.Damage(100,true,false),22),"Guard reduction");
  Require(CombatRules.Damage(100,false,false)==100,"Normal damage");
  Require(CombatRules.InRange(Vector3.zero,new Vector3(3,10,0),3),"Horizontal hit range");
  Require(!CombatRules.InRange(Vector3.zero,new Vector3(4,0,0),3),"Out of range miss");
  Require(CombatRules.Clamp(new Vector3(30,10,40)).magnitude<=13.001f,"Arena boundary");
  foreach(string name in new[]{"Luffy","Kaido"}) {
   var p=Resources.Load<GameObject>("Fighters/"+name);
   Require(p!=null,name+" prefab");
   var a=p.GetComponent<Animation>();
   foreach(string clip in FighterClips)Require(a[clip]!=null,name+" clip "+clip);
   Require(p.GetComponentsInChildren<SkinnedMeshRenderer>().Length>0,name+" skinned mesh");
   Require(a["Punch"].clip.length>0.2f,name+" Punch has length");
   // The preset retarget must move the deform arm chain, not just the root.
   Require(PresetMovesArm(p,name),"preset animation moves "+name+" arm");
   foreach(string combatClip in new[]{"Punch","Combo","Heavy","Gatling","Finisher"}) {
    float previous=0;
    foreach(float fraction in CombatMotion.Contacts(name=="Kaido",combatClip)) {
     Require(fraction>previous&&fraction<1,name+" ordered contacts in "+combatClip);
     previous=fraction;
    }
   }
  }
  ValidateLocomotion();
  var warehouse=Resources.Load<GameObject>("Environment/Warehouse");
  Require(warehouse!=null,"Supplied warehouse arena");
  var floor=warehouse.GetComponentsInChildren<MeshRenderer>().FirstOrDefault(r=>r.gameObject.name=="Plane");
  Require(floor!=null&&floor.bounds.size.x>80&&floor.bounds.size.z>30,"Full-size supplied arena floor");
  Require(Mathf.Abs(floor.bounds.center.y)<.03f,"Arena floor at fighter ground level");
  File.WriteAllText("../validation.txt","PASS: combat rules, both rigged prefabs, all 30 combat clips (15 per fighter), ordered preset contact phases, preset arm motion, Luffy deforming leg motion, helper-foot synchronization, seamless loop, supplied warehouse floor and elevation.\n");
 }

 static bool PresetMovesArm(GameObject prefab,string name) {
  var obj=UnityEngine.Object.Instantiate(prefab);
  try {
   var animation=obj.GetComponent<Animation>();
   var arm=obj.GetComponentsInChildren<Transform>().FirstOrDefault(t=>t.name=="BN_Arm_R07");
   if(!arm)return false;
   var clip=animation["Punch"].clip;
   clip.SampleAnimation(obj,0);Vector3 start=arm.position;
   float moved=0;
   for(int i=1;i<=8;i++){clip.SampleAnimation(obj,clip.length*i/8f);moved=Mathf.Max(moved,Vector3.Distance(start,arm.position));}
   return moved>.12f;
  } finally {UnityEngine.Object.DestroyImmediate(obj);}
 }

 static void ValidateLocomotion() {
  var obj=UnityEngine.Object.Instantiate(Resources.Load<GameObject>("Fighters/Luffy"));
  try {
   var transforms=obj.GetComponentsInChildren<Transform>();
   var clip=obj.GetComponent<Animation>()["Run"].clip;
   var left=transforms.First(t=>t.name=="BN_Cal_L07");
   var right=transforms.First(t=>t.name=="BN_Cal_R07");
   var leftHelper=transforms.First(t=>t.name=="Bip001 L Foot");
   var rightHelper=transforms.First(t=>t.name=="Bip001 R Foot");
   clip.SampleAnimation(obj,0);Vector3 start=left.position;float stride=0;
   for(int frame=0;frame<=24;frame++) {
    clip.SampleAnimation(obj,clip.length*frame/24f);
    stride=Mathf.Max(stride,Vector3.Distance(start,left.position));
    Require(Vector3.Distance(left.position,leftHelper.position)<.025f&&Vector3.Distance(right.position,rightHelper.position)<.025f,"Luffy footwear follows deform bones");
   }
   Require(stride>.8f,"Luffy mesh leg chain actually strides");
   Require(Vector3.Distance(start,left.position)<.01f,"Run animation loop closes");
   File.WriteAllText("../locomotion-validation.txt","PASS: sampled 25 frames; both helper feet track deform ankles within 2.5cm; stride exceeds 0.8m; loop endpoint within 1cm.\n");
  } finally {UnityEngine.Object.DestroyImmediate(obj);}
 }

 static void Require(bool condition,string message) {
  if(!condition)throw new Exception("Validation failed: "+message);
 }
}
