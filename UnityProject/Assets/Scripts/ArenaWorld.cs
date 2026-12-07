using UnityEngine;
using System.Collections.Generic;

namespace GrandLine {
 public static class ArenaWorld {
  public const string ArenaName="ABANDONED WAREHOUSE";
  public static void Build() {
   Random.InitState(71);
   RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Trilight;
   RenderSettings.ambientSkyColor=new Color(.52f,.58f,.70f);
   RenderSettings.ambientEquatorColor=new Color(.38f,.42f,.50f);
   RenderSettings.ambientGroundColor=new Color(.14f,.14f,.17f);
   RenderSettings.fog=true;RenderSettings.fogColor=new Color(.10f,.13f,.19f);
   RenderSettings.fogMode=FogMode.ExponentialSquared;RenderSettings.fogDensity=.0075f;
   RenderSettings.skybox=Resources.Load<Material>("VFX/DaySky");

   var sun=new GameObject("Warehouse daylight").AddComponent<Light>();
   sun.type=LightType.Directional;sun.color=new Color(1,.92f,.8f);sun.intensity=1.22f;
   sun.transform.rotation=Quaternion.Euler(48,-35,0);sun.shadows=LightShadows.Soft;
   sun.shadowStrength=.72f;RenderSettings.sun=sun;

   var prefab=Resources.Load<GameObject>("Environment/Warehouse");
   if(!prefab)throw new System.InvalidOperationException("The supplied warehouse arena prefab is missing.");
   var arena=Object.Instantiate(prefab);arena.name="Supplied Blender Warehouse Arena";
   arena.transform.SetPositionAndRotation(Vector3.zero,Quaternion.identity);arena.transform.localScale=Vector3.one;
   arena.AddComponent<ArenaCutaway>();
   arena.AddComponent<ArenaDust>();

   var fx=Object.FindFirstObjectByType<ArenaEffects>();
   if(fx!=null){
    fx.Ring(Vector3.up*.025f,CombatRules.ArenaRadius+.35f,new Color(.72f,.46f,.22f,.8f));
    fx.Ring(Vector3.up*.03f,CombatRules.ArenaRadius*.62f,new Color(.5f,.32f,.16f,.4f));
   }
   for(int i=-1;i<=1;i++) {
    var light=new GameObject("Warehouse warm fill").AddComponent<Light>();
    light.type=LightType.Point;light.color=new Color(1,.71f,.44f);light.intensity=2.3f;
    light.range=19;light.shadows=LightShadows.None;light.transform.position=new Vector3(i*16,7.4f,0);
   }
   var spotA=new GameObject("Ring key light A").AddComponent<Light>();
   spotA.type=LightType.Spot;spotA.color=new Color(1,.85f,.62f);spotA.intensity=5.4f;spotA.range=34;
   spotA.spotAngle=54;spotA.shadows=LightShadows.None;spotA.transform.position=new Vector3(-7,13,-4);
   spotA.transform.LookAt(new Vector3(0,0,0));
   var spotB=new GameObject("Ring key light B").AddComponent<Light>();
   spotB.type=LightType.Spot;spotB.color=new Color(.62f,.5f,1);spotB.intensity=4.2f;spotB.range=34;
   spotB.spotAngle=48;spotB.shadows=LightShadows.None;spotB.transform.position=new Vector3(8,13,5);
   spotB.transform.LookAt(new Vector3(0,0,0));
  }
 }

 // Open-roof export plus temporary camera-side cutaways preserve clear combat views.
 public sealed class ArenaCutaway:MonoBehaviour {
  Renderer[] walls;readonly List<Renderer> hidden=new List<Renderer>();ArenaGame game;
  void Start(){game=Object.FindFirstObjectByType<ArenaGame>();var list=new List<Renderer>();foreach(var r in GetComponentsInChildren<Renderer>())if(r.bounds.max.y>2&&r.bounds.size.y>.6f)list.Add(r);walls=list.ToArray();}
  void LateUpdate(){
   foreach(var r in hidden)if(r)r.enabled=true;hidden.Clear();
   if(game==null||game.cameraRig==null||game.luffy==null)return;
   Vector3 eye=game.cameraRig.transform.position;
   foreach(var r in walls){
    var bounds=r.bounds;bounds.Expand(.7f);
    foreach(var fighter in new[]{game.luffy,game.kaido}){
     Vector3 aim=fighter.Position+Vector3.up*1.7f;Vector3 delta=aim-eye;
     if(bounds.IntersectRay(new Ray(eye,delta.normalized),out float distance)&&distance<delta.magnitude-.8f){r.enabled=false;hidden.Add(r);break;}
    }
   }
  }
 }

 // Slow volumetric-looking dust, made from soft glow quads so no particle
 // texture dependency is needed.
 public sealed class ArenaDust:MonoBehaviour {
  class Mote{public Transform t;public float phase,speed,radius,height,size;}
  readonly List<Mote> motes=new List<Mote>();
  Material material;
  void Start(){
   var baseMat=Resources.Load<Material>("VFX/Glow");
   material=baseMat?new Material(baseMat):new Material(Shader.Find("Sprites/Default"));
   material.color=new Color(.9f,.82f,.66f,.10f);
   for(int i=0;i<34;i++){
    var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
    Destroy(q.GetComponent<Collider>());q.name="Warehouse dust";
    q.GetComponent<Renderer>().sharedMaterial=material;
    q.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    float size=Random.Range(.035f,.11f);
    q.transform.localScale=new Vector3(size,size,1);
    motes.Add(new Mote{t=q.transform,phase=Random.Range(0,Mathf.PI*2),speed=Random.Range(.04f,.18f),radius=Random.Range(1.5f,12f),height=Random.Range(.4f,7f),size=size});
   }
  }
  void Update(){
   var cam=Camera.main;
   for(int i=0;i<motes.Count;i++){
    var m=motes[i];
    m.height+=m.speed*Time.deltaTime;
    if(m.height>7.5f){m.height=.2f;m.phase+=Random.Range(.5f,2f);}
    float a=m.phase+Time.time*(.06f+i*.003f);
    m.t.position=new Vector3(Mathf.Cos(a)*m.radius,m.height,Mathf.Sin(a)*m.radius);
    m.t.localScale=new Vector3(m.size,m.size,1)*(1+Mathf.Sin(Time.time*.7f+i)*.15f);
    if(cam)m.t.rotation=cam.transform.rotation;
   }
  }
  void OnDestroy(){if(material)Destroy(material);}
 }
}
