using UnityEngine;
using System.Linq;

namespace GrandLine {
 public sealed class Fighter {
    public GameObject root, model;
    public Animation animation;
    public bool boss;
    public float hp,maxHp,stamina=100,haki=0,attackTime=-1,attackDuration,impactAt,damage,reach,stun,dodge,invulnerable,cooldown,specialCooldown;
    public int combo,attackKind,impactIndex;
    public float[] impactFractions;
    public bool guarding,hitApplied;
    public Vector3 dodgeDirection,attackOrigin,attackDirection;
    public string currentClip="";
    public float hurtFlash;
    public bool Moving {get;private set;}
    public Vector3 Position { get=>root.transform.position; set=>root.transform.position=CombatRules.Clamp(value); }
    public bool Busy=>attackTime>=0 || stun>0 || dodge>0 || hp<=0;
    public bool Alive=>hp>0;

    public Fighter(string name, bool isBoss, Vector3 position) {
      boss=isBoss;maxHp=boss?1250:500;hp=maxHp;
      root=new GameObject(name);Position=position;
      model=Object.Instantiate(Resources.Load<GameObject>("Fighters/"+name),root.transform);
      model.transform.localPosition=Vector3.zero;
      animation=model.GetComponent<Animation>();
      foreach(var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())r.updateWhenOffscreen=true;
      Play("Idle");
    }

    public void Face(Vector3 p,float dt) {
      var d=p-Position;d.y=0;
      if(d.sqrMagnitude>.01f)root.transform.rotation=Quaternion.Slerp(root.transform.rotation,Quaternion.LookRotation(d),Mathf.Clamp01(dt*13));
    }

    public void Move(Vector3 velocity,float dt) {
      Vector3 before=Position;Position+=velocity*dt;
      Vector3 actual=dt>0?(Position-before)/dt:Vector3.zero;
      Moving=actual.sqrMagnitude>.01f;
      if(Moving){
        Face(Position+actual,dt);
        float cycleDistance=boss?3.2f:1.92f*1.15f;
        float length=ClipLength("Run")>0?ClipLength("Run"):.8f;
        Play("Run",Mathf.Clamp(actual.magnitude*length/cycleDistance,.2f,3));
      } else Play(guarding?"Guard":"Idle");
    }

    public AnimationState State(string clip) => animation?animation[clip]:null;
    public float ClipLength(string clip) { var s=State(clip); return s!=null&&s.clip!=null?s.clip.length:0f; }
    public bool HasClip(string clip) => State(clip)!=null;

    public void Play(string clip,float speed=1,bool restart=false) {
      if(!animation)return;
      var state=animation[clip];if(state==null)return;
      state.speed=speed;
      if(!restart && currentClip==clip && animation.IsPlaying(clip))return;
      currentClip=clip;
      if(restart)animation.Stop(clip);
      animation.CrossFade(clip,.12f);
    }

    public void Tick(float dt) {
      Moving=false;
      stun=Mathf.Max(0,stun-dt);
      invulnerable=Mathf.Max(0,invulnerable-dt);
      cooldown=Mathf.Max(0,cooldown-dt);
      specialCooldown=Mathf.Max(0,specialCooldown-dt);
      hurtFlash=Mathf.Max(0,hurtFlash-dt*4);
      if(!guarding && !Busy)stamina=Mathf.Min(100,stamina+dt*24);
      if(dodge>0){dodge-=dt;Move(dodgeDirection*15,dt);}
      if(hp<=0)Play("Down");
    }
 }
}
