using UnityEngine;
using System.Collections.Generic;
using UnityEngine.Video;
using System.IO;

namespace GrandLine {
 public class ArenaEffects:MonoBehaviour {
    public static readonly Color Gold=new Color(1,.68f,.22f);
    public static readonly Color Red=new Color(1,.20f,.18f);
    public static readonly Color Violet=new Color(.66f,.35f,1);
    public static readonly Color Cyan=new Color(.36f,.9f,1);
    public static readonly Color White=new Color(.95f,.97f,1);

    class Effect {
      public Transform transform;
      public LineRenderer line;
      public Material mat;
      public float life,total,growth,spin;
      public Vector3 velocity;
      public Color color;
      public bool billboard;
    }

    readonly List<Effect> effects=new List<Effect>();
    readonly List<FighterShield> shields=new List<FighterShield>();
    Material glow;
    AudioSource sound;
    AudioSource music;
    AudioClip hitLight,hitHeavy,whoosh,guardClip,koClip,roarClip,dodgeClip;
    public float sfxVolume=.8f;
    public float musicVolume=.42f;

    public void Init() {
      var glowBase=Resources.Load<Material>("VFX/Glow");
      glow=glowBase?new Material(glowBase):new Material(Shader.Find("Arena/Glow"));
      sound=gameObject.AddComponent<AudioSource>();sound.playOnAwake=false;sound.spatialBlend=0;
      music=gameObject.AddComponent<AudioSource>();music.playOnAwake=false;music.loop=true;music.spatialBlend=0;
      hitLight=MakeTone(170,.13f,.45f,.55f,.7f);
      hitHeavy=MakeTone(62,.38f,.7f,.2f,.35f);
      whoosh=MakeSweep(900,120,.18f,.55f);
      guardClip=MakeTone(640,.16f,.2f,1f,.25f);
      koClip=MakeTone(46,.9f,.8f,.1f,.2f);
      roarClip=MakeGrowl(1.1f);
      dodgeClip=MakeSweep(300,1400,.16f,.3f);
      music.clip=MakeAmbience(9f);
      music.volume=musicVolume*0.5f;
      music.Play();
    }

    public void SetVolumes(float sfx,float mus) {
      sfxVolume=Mathf.Clamp01(sfx);musicVolume=Mathf.Clamp01(mus);
      if(music)music.volume=musicVolume*.5f;
    }

    AudioClip MakeTone(float freq,float duration,float noise,float slide,float gain) {
      int rate=22050,n=(int)(rate*duration);float[] data=new float[n];var rnd=new System.Random(19);
      for(int i=0;i<n;i++){
        float t=i/(float)rate,u=t/duration;
        float f=freq*(1-u*(1-slide));
        float env=Mathf.Pow(1-u,2.2f)*Mathf.SmoothStep(0,1,Mathf.Min(1,u*40));
        data[i]=(Mathf.Sin(t*f*Mathf.PI*2)*.65f+((float)rnd.NextDouble()*2-1)*noise*.35f)*env*gain;
      }
      var c=AudioClip.Create("GrandLine tone",n,1,rate,false);c.SetData(data,0);return c;
    }
    AudioClip MakeSweep(float a,float b,float duration,float gain) {
      int rate=22050,n=(int)(rate*duration);float[] data=new float[n];var rnd=new System.Random(7);
      for(int i=0;i<n;i++){
        float t=i/(float)rate,u=t/duration;float f=Mathf.Lerp(a,b,u);
        float env=Mathf.Sin(u*Mathf.PI)*gain;
        data[i]=(Mathf.Sin(t*f*Mathf.PI*2)*.4f+((float)rnd.NextDouble()*2-1)*.25f)*env;
      }
      var c=AudioClip.Create("GrandLine whoosh",n,1,rate,false);c.SetData(data,0);return c;
    }
    AudioClip MakeGrowl(float duration) {
      int rate=22050,n=(int)(rate*duration);float[] data=new float[n];var rnd=new System.Random(31);
      float low=0;
      for(int i=0;i<n;i++){
        float t=i/(float)rate,u=t/duration;
        low=low*.94f+((float)rnd.NextDouble()*2-1)*.06f;
        float env=Mathf.Sin(Mathf.Clamp01(u)*Mathf.PI)*Mathf.Pow(1-u,.4f);
        data[i]=(Mathf.Sin(t*58*Mathf.PI*2)*.35f+low*2.4f)*env*.55f;
      }
      var c=AudioClip.Create("GrandLine roar",n,1,rate,false);c.SetData(data,0);return c;
    }
    AudioClip MakeAmbience(float duration) {
      int rate=22050,n=(int)(rate*duration);float[] data=new float[n];var rnd=new System.Random(11);
      float brown=0,brown2=0;
      for(int i=0;i<n;i++){
        float t=i/(float)rate,u=t/duration;
        brown=brown*.985f+((float)rnd.NextDouble()*2-1)*.015f;
        brown2=brown2*.995f+((float)rnd.NextDouble()*2-1)*.005f;
        float drone=Mathf.Sin(t*55*Mathf.PI*2)*.05f+Mathf.Sin(t*82.5f*Mathf.PI*2)*.03f;
        float pulse=Mathf.Pow(.5f+.5f*Mathf.Sin(t*Mathf.PI*2*.5f),3)*.02f;
        data[i]=(brown*1.6f+brown2*2.4f+drone)*.55f+pulse;
      }
      var c=AudioClip.Create("GrandLine ambience",n,1,rate,false);c.SetData(data,0);return c;
    }

    public void Sound(int kind,float volume=1f) {
      AudioClip clip=kind==0?hitLight:kind==1?hitHeavy:kind==2?dodgeClip:kind==3?guardClip:whoosh;
      sound.PlayOneShot(clip,sfxVolume*volume);
    }
    public void Ko() { sound.PlayOneShot(koClip,sfxVolume); }
    public void Roar() { sound.PlayOneShot(roarClip,sfxVolume); }
    public void Whoosh() { sound.PlayOneShot(whoosh,sfxVolume*.7f); }
    public void Guard() { sound.PlayOneShot(guardClip,sfxVolume*.8f); }
    public void SetMusicVolume(float value) { musicVolume=Mathf.Clamp01(value);if(music)music.volume=musicVolume*.5f; }

    Effect Add(Effect e) { effects.Add(e);return e; }

    public LineRenderer Line(string effectName,Vector3[] points,Color color,float width,float life=0,float growth=0) {
      var o=new GameObject(effectName);var line=o.AddComponent<LineRenderer>();
      line.positionCount=points.Length;line.SetPositions(points);
      line.widthMultiplier=width;line.material=new Material(Shader.Find("Sprites/Default"));
      line.startColor=line.endColor=color;line.numCapVertices=4;line.numCornerVertices=2;
      if(life>0)Add(new Effect{transform=o.transform,line=line,life=life,total=life,mat=line.material,color=color,growth=growth});
      return line;
    }

    public LineRenderer Ring(Vector3 p,float radius,Color color,float life=0,float growth=0) {
      var pts=new Vector3[65];
      for(int i=0;i<pts.Length;i++){float a=i/64f*Mathf.PI*2;pts[i]=new Vector3(Mathf.Cos(a)*radius,.04f,Mathf.Sin(a)*radius);}
      var line=Line("Haki ring",pts,color,.055f,life,growth);
      line.useWorldSpace=false;line.transform.position=p;
      return line;
    }

    public void Burst(Vector3 p,Color color,int count=20,float force=5) {
      Ring(new Vector3(p.x,.08f,p.z),.35f,color,.45f,7);
      for(int i=0;i<count;i++) {
        var o=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(o.GetComponent<Collider>());o.name="Impact spark";o.transform.position=p;
        float size=Random.Range(.06f,.16f);
        o.transform.localScale=new Vector3(size,size,1);
        var mat=new Material(glow);mat.color=color;
        o.GetComponent<Renderer>().material=mat;
        float life=Random.Range(.25f,.55f);
        Add(new Effect{transform=o.transform,life=life,total=life,velocity=Random.onUnitSphere*force+Vector3.up*2f,mat=mat,color=color,billboard=true,spin=Random.Range(-360,360)});
      }
      var flare=GameObject.CreatePrimitive(PrimitiveType.Quad);
      Destroy(flare.GetComponent<Collider>());flare.name="Impact flare";
      flare.transform.position=p;flare.transform.localScale=Vector3.one*.9f;
      var fm=new Material(glow);fm.color=color;
      flare.GetComponent<Renderer>().material=fm;
      Add(new Effect{transform=flare.transform,life=.18f,total=.18f,mat=fm,color=color,billboard=true});
    }

    public void Slash(Vector3 p,Vector3 direction,Color color,float scale=1) {
      Vector3 side=Vector3.Cross(Vector3.up,direction).normalized;
      if(side.sqrMagnitude<.1f)side=Vector3.right;
      for(int arc=0;arc<2;arc++){
        var pts=new Vector3[13];
        float start=arc==0?-1.15f:-.9f;
        for(int i=0;i<pts.Length;i++){
          float a=start+i/12f*2.2f;
          pts[i]=p+side*Mathf.Sin(a)*1.15f*scale+Vector3.up*Mathf.Cos(a)*1.15f*scale+(arc==0?Vector3.zero:direction*.12f);
        }
        Line("Slash arc",pts,color,.075f*scale,.22f);
      }
      Burst(p,color,10,4);
    }

    public void Lightning(Vector3 a,Vector3 b,Color color,float scale=1) {
      for(int branch=0;branch<2;branch++){
        var p=new Vector3[13];
        for(int i=0;i<p.Length;i++){
          p[i]=Vector3.Lerp(a,b,i/12f)+(i==0||i==12?Vector3.zero:Random.insideUnitSphere*.5f*scale);
        }
        Line("Conqueror lightning",p,color,.07f*scale,.2f);
      }
      Burst(b,color,8,3);
    }

    public void Beam(Vector3 a,Vector3 b,Color color,float width=.18f) {
      Line("Beam core",new[]{a,b},color,width,.4f);
      Line("Beam glow",new[]{a,b},new Color(color.r,color.g,color.b,.45f),width*3f,.4f);
      Burst(a,color,10,4);
      Burst(b,color,26,8);
      Ring(new Vector3(b.x,.1f,b.z),.8f,color,.5f,8);
    }

    public void Cracks(Vector3 p,Color color,float radius=2.2f) {
      for(int i=0;i<9;i++){
        float a=i/9f*Mathf.PI*2+Random.Range(-.15f,.15f);
        float len=radius*Random.Range(.55f,1.1f);
        var pts=new[]{p+Vector3.up*.03f,new Vector3(p.x+Mathf.Cos(a)*len*1.1f,.03f,p.z+Mathf.Sin(a)*len*1.1f)};
        Line("Ground crack",pts,color,.04f,.7f);
      }
      Ring(new Vector3(p.x,.06f,p.z),.5f,color,.65f,16);
      Burst(p+Vector3.up*.2f,color,20,5);
    }

    public void DodgeTrail(Fighter fighter) {
      for(int i=0;i<3;i++){
        Vector3 p=fighter.Position-fighter.dodgeDirection*(.6f+i*.55f)+Vector3.up*(.15f+i*.28f);
        Ring(p,.35f+i*.18f,new Color(Cyan.r,Cyan.g,Cyan.b,.5f),.28f,3);
      }
    }

    public void Aura(Fighter fighter,Color color) {
      if(fighter.root==null)return;
      var o=new GameObject(fighter.root.name+" aura");
      o.transform.SetParent(fighter.root.transform,false);
      var aura=o.AddComponent<FighterAura>();
      aura.Init(fighter,color);
    }

    public void Shield(Fighter fighter,Color color,float duration=.35f) {
      var o=new GameObject("Guard shield");
      o.transform.position=fighter.Position+Vector3.up*(fighter.boss?1.7f:1.15f);
      var shield=o.AddComponent<FighterShield>();
      shield.Init(fighter,color,duration);
      shields.Add(shield);
    }

    public void Video(Vector3 position,int index) {
      if(SystemInfo.graphicsDeviceType==UnityEngine.Rendering.GraphicsDeviceType.Null)return;
      var obj=GameObject.CreatePrimitive(PrimitiveType.Quad);
      Destroy(obj.GetComponent<Collider>());obj.name="Supplied effect video";
      obj.transform.position=position;
      obj.transform.localScale=Vector3.one*(index==2?6.5f:5.5f);
      var texture=new RenderTexture(640,640,0);
      var src=Resources.Load<Material>("VFX/Video");
      var material=new Material(src?src:new Material(Shader.Find("Arena/VideoAdditive")));
      material.mainTexture=texture;material.SetColor("_Color",new Color(1,.62f,.32f,.62f));
      obj.GetComponent<Renderer>().material=material;
      var video=obj.AddComponent<VideoPlayer>();
      string file=Path.Combine(Application.streamingAssetsPath,"Vid "+index+".mp4");
      video.url=file;video.renderMode=VideoRenderMode.RenderTexture;video.targetTexture=texture;
      video.audioOutputMode=VideoAudioOutputMode.None;video.isLooping=false;video.playbackSpeed=1.15f;video.Play();
      var cleanup=obj.AddComponent<VideoCleanup>();cleanup.texture=texture;cleanup.material=material;
      Destroy(obj,1.5f);
      Ring(position,.6f,Gold,.7f,10);
    }

    void Update() {
      var cam=Camera.main;
      for(int i=effects.Count-1;i>=0;i--) {
        var e=effects[i];
        e.life-=Time.deltaTime;
        if(e.life<=0){
          if(e.mat)Destroy(e.mat);
          if(e.transform)Destroy(e.transform.gameObject);
          effects.RemoveAt(i);continue;
        }
        e.transform.position+=e.velocity*Time.deltaTime;
        if(e.growth>0)e.transform.localScale+=Vector3.one*e.growth*Time.deltaTime;
        if(e.spin!=0)e.transform.Rotate(0,0,e.spin*Time.deltaTime);
        if(e.billboard&&cam)e.transform.rotation=cam.transform.rotation;
        float a=e.total>0?Mathf.Clamp01(e.life/e.total):0;
        if(e.line){var c=new Color(e.color.r,e.color.g,e.color.b,a);e.line.startColor=e.line.endColor=c;}
        else if(e.mat)e.mat.color=new Color(e.color.r,e.color.g,e.color.b,e.color.a*a);
      }
      for(int i=shields.Count-1;i>=0;i--){if(shields[i]==null)shields.RemoveAt(i);}
    }

    void OnDestroy(){Time.timeScale=1;}
 }

 public class FighterAura:MonoBehaviour {
    class Wisp{public Transform t;public Material m;public float phase,speed,radius,height,size;}
    Fighter fighter;Color color;readonly List<Wisp> wisps=new List<Wisp>();
    public void Init(Fighter f,Color c) {
      fighter=f;color=c;
      var glowBase=Resources.Load<Material>("VFX/Glow");
      var shader=Shader.Find("Sprites/Default");
      for(int i=0;i<18;i++){
        var q=GameObject.CreatePrimitive(PrimitiveType.Quad);
        Destroy(q.GetComponent<Collider>());q.name="Aura wisp";
        var mat=glowBase?new Material(glowBase):new Material(shader);mat.color=new Color(c.r,c.g,c.b,Random.Range(.18f,.5f));
        q.GetComponent<Renderer>().material=mat;
        float size=Random.Range(.035f,.12f);q.transform.localScale=new Vector3(size,size*Random.Range(1.5f,3.5f),1);
        wisps.Add(new Wisp{t=q.transform,m=mat,phase=Random.Range(0,Mathf.PI*2),speed=Random.Range(.15f,.6f),radius=Random.Range(.25f,.85f),height=Random.Range(0,2.2f),size=size});
      }
    }
    void Update() {
      if(fighter==null||fighter.root==null){Cleanup();return;}
      var cam=Camera.main;
      float baseY=fighter.boss?1.6f:1.0f;
      for(int i=0;i<wisps.Count;i++){
        var w=wisps[i];
        w.height+=w.speed*Time.deltaTime;
        float wrap=movingDistance(w);
        if(w.height>wrap){w.height=0;w.phase=Random.Range(0,Mathf.PI*2);}
        float a=w.phase+Time.time*(.5f+i*.07f);
        var p=fighter.Position+new Vector3(Mathf.Cos(a)*w.radius,baseY+w.height,Mathf.Sin(a)*w.radius);
        w.t.position=p;
        if(cam)w.t.rotation=cam.transform.rotation;
        float alpha=Mathf.Sin(Mathf.Clamp01(w.height/wrap)*Mathf.PI)*.35f+.1f;
        w.m.color=new Color(color.r,color.g,color.b,alpha);
      }
    }
    void Cleanup(){
      foreach(var w in wisps)if(w.t)Destroy(w.t.gameObject);
      wisps.Clear();
      Destroy(gameObject);
    }
    float movingDistance(Wisp w)=>fighter.boss?2.4f:1.9f;
    void OnDestroy(){foreach(var w in wisps)if(w.m)Destroy(w.m);}
 }

 public class FighterShield:MonoBehaviour {
    Fighter fighter;LineRenderer[] rings;Material[] mats;float life,total;Color color;
    public void Init(Fighter f,Color c,float duration) {
      fighter=f;color=c;life=total=duration;
      rings=new LineRenderer[3];mats=new Material[3];
      for(int r=0;r<3;r++){
        var go=new GameObject("Shield ring");go.transform.SetParent(transform,false);
        var line=go.AddComponent<LineRenderer>();
        var pts=new Vector3[49];
        for(int i=0;i<pts.Length;i++){
          float a=i/48f*Mathf.PI*2;
          pts[i]=new Vector3(Mathf.Cos(a),Mathf.Sin(a)*.16f,Mathf.Sin(a))*1.0f;
        }
        line.positionCount=pts.Length;line.SetPositions(pts);line.useWorldSpace=false;
        line.loop=true;line.widthMultiplier=.055f;line.numCapVertices=3;
        var mat=new Material(Shader.Find("Sprites/Default"));line.material=mat;
        line.startColor=line.endColor=new Color(c.r,c.g,c.b,.55f);
        rings[r]=line;mats[r]=mat;
      }
      transform.rotation=Quaternion.Euler(0,0,0);
    }
    void Update() {
      if(fighter==null||fighter.root==null){Destroy(gameObject);return;}
      life-=Time.deltaTime;
      if(life<=0){Destroy(gameObject);return;}
      transform.position=fighter.Position+Vector3.up*(fighter.boss?1.7f:1.15f);
      float pulse=1+Mathf.Sin(Time.time*22)*.05f;
      transform.localScale=Vector3.one*pulse*(fighter.boss?1.5f:1f);
      transform.rotation=Quaternion.Euler(Mathf.Sin(Time.time*2)*8,Time.time*40,0);
      float alpha=Mathf.Clamp01(life/total)*.6f;
      for(int i=0;i<rings.Length;i++)rings[i].startColor=rings[i].endColor=new Color(color.r,color.g,color.b,alpha);
    }
    void OnDestroy(){foreach(var m in mats)if(m)Destroy(m);}
 }

 public class VideoCleanup:MonoBehaviour {public RenderTexture texture;public Material material;void Update(){var cam=Camera.main;if(cam)transform.rotation=Quaternion.LookRotation(transform.position-cam.transform.position,Vector3.up);}void OnDestroy(){if(texture){texture.Release();Destroy(texture);}if(material)Destroy(material);}}
}
