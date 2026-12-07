using UnityEngine;
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;

namespace GrandLine {
 public class ArenaGame:MonoBehaviour {
    public enum Mode { Title, Intro, Fight, Result }
    public enum Difficulty { Easy, Normal, Hard }
    [Serializable] public class DamagePopup {public Vector3 world;public string text;public Color color;public float age,life=1.15f,size=24f;}

    public Mode mode=Mode.Title;
    public Difficulty difficulty=Difficulty.Normal;
    public Fighter luffy,kaido;
    public ArenaEffects fx;
    public Camera cameraRig;
    public bool demo,paused,muted,help,settings,ctlPrompt;
    public float elapsed,introTime,shake,flash,bannerTime,hitStop,roundTime=180;
    public string banner="",result="";
    public int hits,bestCombo;
    public bool enraged;
    public Vector3 warningPosition;
    public float warningTime,warningDuration;
    public int bossMove;
    public float healthGhostLuffy,healthGhostKaido;
    public float comboTime,comboWindow=2.2f;
    public readonly List<DamagePopup> popups=new List<DamagePopup>();
    public bool cameraShake=true,damageNumbers=true;
    public float musicVolume=.55f,sfxVolume=.8f;
    public float resultTime;
    public int dealtHits,receivedHits,dodges,blockedHits;

    float think=1.4f,comboExpire,demoThink,orbit=0,autoTime,roarTime;
    float zoom=1f,bufferTime;
    int bufferedAttack=-1;
    LineRenderer warning;
    bool smoke,capture,introPlayed,titleOrbit;
    Vector3 cameraSide=Vector3.back;
    bool movementCheck;float movementTime;int movementCapture=-1;
    float fovKick;

    void Start() {
      Application.targetFrameRate=60;QualitySettings.vSyncCount=1;
      fx=gameObject.AddComponent<ArenaEffects>();fx.Init();ApplyAudio();
      ArenaWorld.Build();
      cameraRig=new GameObject("Battle Camera").AddComponent<Camera>();
      cameraRig.tag="MainCamera";cameraRig.fieldOfView=42;cameraRig.nearClipPlane=.1f;cameraRig.farClipPlane=220;
      cameraRig.backgroundColor=new Color(.32f,.43f,.55f);cameraRig.clearFlags=CameraClearFlags.Skybox;
      cameraRig.gameObject.AddComponent<AudioListener>();
      Spawn();TitlePose();
      gameObject.AddComponent<ArenaHUD>().game=this;
      string[] args=Environment.GetCommandLineArgs();
      smoke=Array.IndexOf(args,"--smoke-test")>=0;
      capture=Array.IndexOf(args,"--capture")>=0;
      if(Array.IndexOf(args,"--hard")>=0)difficulty=Difficulty.Hard;
      if(Array.IndexOf(args,"--easy")>=0)difficulty=Difficulty.Easy;
      if(smoke||capture)Begin(true);
      if(Array.IndexOf(args,"--capture-title")>=0)StartCoroutine(CaptureTitle());
      if(Array.IndexOf(args,"--scenario-check")>=0)RunCombatChecks();
      if(Array.IndexOf(args,"--movement-check")>=0){Begin(false);movementCheck=true;luffy.Position=Vector3.zero;kaido.Position=new Vector3(8,0,7);}
    }

    public float BossMaxHp=>difficulty==Difficulty.Easy?950:difficulty==Difficulty.Hard?1550:1250;
    public float PlayerMaxHp=>difficulty==Difficulty.Easy?650:difficulty==Difficulty.Hard?420:500;
    public float BossPower=>difficulty==Difficulty.Easy?.8f:difficulty==Difficulty.Hard?1.2f:1f;
    public float BossTempo=>difficulty==Difficulty.Easy?.85f:difficulty==Difficulty.Hard?1.15f:1f;
    public string DifficultyName=>difficulty.ToString().ToUpperInvariant();

    public void ApplyAudio(){if(fx!=null)fx.SetVolumes(sfxVolume,musicVolume);}

    void Spawn() {
      if(luffy!=null)Destroy(luffy.root);
      if(kaido!=null)Destroy(kaido.root);
      luffy=new Fighter("Luffy",false,new Vector3(-4,0,-1));
      kaido=new Fighter("Kaido",true,new Vector3(4,0,1));
      luffy.root.transform.rotation=Quaternion.LookRotation(kaido.Position-luffy.Position);
      kaido.root.transform.rotation=Quaternion.LookRotation(luffy.Position-kaido.Position);
      healthGhostLuffy=luffy.maxHp;healthGhostKaido=kaido.maxHp;
      fx.Aura(luffy,new Color(1,.92f,.8f));
      fx.Aura(kaido,new Color(.55f,.35f,1));
    }

    public void Begin(bool watch) {
      StopAllCoroutines();
      Spawn();demo=watch;mode=Mode.Intro;introTime=0;elapsed=0;roundTime=180;enraged=false;paused=false;settings=false;
      hits=bestCombo=dealtHits=receivedHits=dodges=blockedHits=0;think=1.5f;demoThink=.6f;comboExpire=0;
      comboTime=0;orbit=0;zoom=1f;cameraSide=Vector3.back;introPlayed=false;roarTime=0;bufferedAttack=-1;fovKick=0;
      popups.Clear();
      luffy.maxHp=PlayerMaxHp;luffy.hp=PlayerMaxHp;luffy.stamina=100;luffy.guarding=false;luffy.combo=0;
      kaido.maxHp=BossMaxHp;kaido.hp=BossMaxHp;
      healthGhostLuffy=luffy.maxHp;healthGhostKaido=kaido.maxHp;
      Debug.Log("ARENA_BEGIN "+(watch?"AUTO":"PLAYER")+" "+difficulty);
      if(warning)Destroy(warning.gameObject);
      luffy.haki=watch?40:0;
      Announce(ArenaWorld.ArenaName,2.3f);
    }

    void TitlePose() {
      luffy.Position=new Vector3(2.4f,0,-1.3f);kaido.Position=new Vector3(6.0f,0,1.0f);
      luffy.root.transform.rotation=Quaternion.LookRotation(kaido.Position-luffy.Position);
      kaido.root.transform.rotation=Quaternion.LookRotation(luffy.Position-kaido.Position);
      luffy.Play("Idle");kaido.Play("Idle");
    }

    public void Title() {
      mode=Mode.Title;paused=false;settings=false;help=false;warningTime=0;
      if(warning)Destroy(warning.gameObject);
      Spawn();TitlePose();popups.Clear();
    }

    public void Announce(string text,float duration=1.5f){banner=text;bannerTime=duration;}

    void Update() {
      float real=Time.unscaledDeltaTime;
      flash=Mathf.Max(0,flash-real*3);
      shake=Mathf.Max(0,shake-real*2);
      bannerTime=Mathf.Max(0,bannerTime-real);
      for(int i=popups.Count-1;i>=0;i--){popups[i].age+=real;if(popups[i].age>=popups[i].life)popups.RemoveAt(i);}
      if(healthGhostLuffy>luffy.hp)healthGhostLuffy=Mathf.MoveTowards(healthGhostLuffy,luffy.hp,real*70);
      if(healthGhostKaido>kaido.hp)healthGhostKaido=Mathf.MoveTowards(healthGhostKaido,kaido.hp,real*70);

      if(Input.GetKeyDown(KeyCode.M)){muted=!muted;AudioListener.volume=muted?0:1;Announce(muted?"AUDIO MUTED":"AUDIO ON",.7f);}
      if(Input.GetKeyDown(KeyCode.F1)||PadDown(6)){
        if(mode==Mode.Fight&&!help)paused=true;
        help=!help;if(!help&&mode==Mode.Fight)paused=false;
      }
      if(Input.GetKeyDown(KeyCode.Escape)||PadDown(7)){
        if(help){help=false;}
        else if(settings){settings=false;}
        else if(mode!=Mode.Title){paused=!paused;}
      }
      if(Input.GetKeyDown(KeyCode.O)&&(mode==Mode.Title||mode==Mode.Fight)){settings=!settings;}
      if(Input.GetKeyDown(KeyCode.Return)&&mode==Mode.Title)Begin(false);
      if(Input.GetKeyDown(KeyCode.R)&&mode==Mode.Result)Begin(demo);
      if(mode==Mode.Title&&PadDown(0))Begin(false);
      if((mode==Mode.Result)&&PadDown(0))Begin(demo);

      bool menu=mode==Mode.Title||paused||help||settings||mode==Mode.Result;
      Cursor.visible=menu;
      Cursor.lockState=CursorLockMode.None;

      if(paused||help||settings){Time.timeScale=0;return;}
      if(hitStop>0){hitStop-=real;Time.timeScale=.08f;}else Time.timeScale=1;
      float dt=Time.deltaTime;

      if(mode==Mode.Title){
        luffy.Play("Idle");kaido.Play("Idle");
        return;
      }
      if(mode==Mode.Intro){
        introTime+=dt;
        if(!introPlayed){luffy.Play("Intro",1.05f,true);kaido.Play("Intro",.95f,true);introPlayed=true;}
        if(introTime>2.8f){
          mode=Mode.Fight;luffy.Play("Idle");kaido.Play("Idle");
          if(kaido.hp<kaido.maxHp*.5f)enraged=true;
          Announce("FIGHT",.8f);
        }
        return;
      }
      if(mode==Mode.Result){resultTime+=dt;orbit+=dt*10;return;}
      if(mode!=Mode.Fight)return;

      elapsed+=dt;roundTime-=dt;
      comboTime=Mathf.Max(0,comboTime-dt);
      if(comboTime<=0)hits=0;
      luffy.Tick(dt);kaido.Tick(dt);luffy.guarding=false;
      bufferTime=Mathf.Max(0,bufferTime-dt);
      if(bufferTime<=0)bufferedAttack=-1;

      if(movementCheck){MovementCheck(dt);return;}
      if(demo)AutoPlayer(dt);else Player(dt);
      if(bufferedAttack>=0&&!luffy.Busy&&!demo){int kind=bufferedAttack;bufferedAttack=-1;bufferTime=0;Attack(luffy,kind);}
      Boss(dt);
      AttackTick(luffy,kaido,dt);AttackTick(kaido,luffy,dt);
      if(!luffy.Busy&&!luffy.Moving)luffy.Face(kaido.Position,dt);
      if(!kaido.Busy&&!kaido.Moving)kaido.Face(luffy.Position,dt);
      Separate();
      if(luffy.hp<=0||kaido.hp<=0||roundTime<=0)Finish();
      fovKick=Mathf.MoveTowards(fovKick,0,real*2.2f);
      autoTime+=real;
      if(capture&&autoTime>9){capture=false;StartCoroutine(Capture());}
      if(smoke&&autoTime>45){smoke=false;WriteSmoke();}
    }

    bool PadDown(int button)=>Input.GetKeyDown((KeyCode)((int)KeyCode.JoystickButton0+button));
    bool Pad(int button)=>Input.GetKey((KeyCode)((int)KeyCode.JoystickButton0+button));

    void Player(float dt) {
      if(luffy.hp<=0)return;
      Vector3 forward=Vector3.ProjectOnPlane(cameraRig.transform.forward,Vector3.up).normalized;
      Vector3 move=forward*Input.GetAxisRaw("Vertical")+cameraRig.transform.right*Input.GetAxisRaw("Horizontal");
      move=Vector3.ClampMagnitude(move,1);
      if(Input.GetKeyDown(KeyCode.Space)||PadDown(1))
        Dodge(move.sqrMagnitude>.1f?move:(luffy.Position-kaido.Position).normalized);
      luffy.guarding=((Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift)||Pad(4))&&!luffy.Busy&&luffy.stamina>5);
      int attack=-1;
      if(Input.GetKeyDown(KeyCode.J)||Input.GetMouseButtonDown(0)||PadDown(0))attack=0;
      if(Input.GetKeyDown(KeyCode.K)||Input.GetMouseButtonDown(1)||PadDown(2))attack=1;
      if(Input.GetKeyDown(KeyCode.E)||PadDown(3))attack=2;
      if(Input.GetKeyDown(KeyCode.Q)||PadDown(5))attack=3;
      if(attack>=0){
        if(!luffy.Busy)Attack(luffy,attack);
        else {bufferedAttack=attack;bufferTime=.42f;}
      }
      if(Input.GetKey(KeyCode.C)||Input.GetMouseButton(2))orbit+=Input.GetAxis("Mouse X")*4f+dt*55f;
      float scroll=Input.mouseScrollDelta.y;
      if(Mathf.Abs(scroll)>.01f)zoom=Mathf.Clamp(zoom-scroll*.08f,.72f,1.45f);
      if(!luffy.Busy)luffy.Move(move*(luffy.guarding?2f:5f),dt);
      if(luffy.guarding&&luffy.stamina>5&&Time.frameCount%18==0)fx.Ring(luffy.Position,.7f,new Color(ArenaEffects.Cyan.r,ArenaEffects.Cyan.g,ArenaEffects.Cyan.b,.4f),.25f,2);
    }

    public bool Dodge(Vector3 direction) {
      if(luffy.Busy||luffy.stamina<24)return false;
      luffy.stamina-=24;
      luffy.dodge=.3f;luffy.invulnerable=.38f;luffy.dodgeDirection=direction.normalized;
      dodges++;fx.Sound(2);fx.DodgeTrail(luffy);fx.Ring(luffy.Position,.5f,ArenaEffects.Cyan,.35f,6);
      return true;
    }

    void AutoPlayer(float dt) {
      demoThink-=dt;
      var delta=kaido.Position-luffy.Position;float distance=delta.magnitude;
      if(luffy.Busy)return;
      if(warningTime>.05f && warningTime<.5f){
        Dodge((luffy.Position-warningPosition).sqrMagnitude>.2f?(luffy.Position-warningPosition).normalized:Vector3.Cross(delta.normalized,Vector3.up));
        return;
      }
      if(luffy.hp<luffy.maxHp*.25f&&distance<4.5f&&kaido.attackTime<0){luffy.guarding=true;luffy.Play("Guard");return;}
      if(distance>2.9f)luffy.Move(delta.normalized*5f,dt);
      else {
        luffy.Play("Idle");
        if(demoThink<=0){
          int kind=luffy.haki>=100?3:luffy.specialCooldown<=0&&luffy.haki>=25?2:luffy.combo%3==2?1:0;
          Attack(luffy,kind);demoThink=.55f;
        }
      }
    }

    public bool Attack(Fighter f,int kind) {
      if(f.Busy||f.cooldown>0)return false;
      if(!f.boss && kind==2 && (f.haki<25 || f.specialCooldown>0)){
        Announce(f.specialCooldown>0?"JET CULVERIN RECHARGING":"BUILD 25 HAKI TO USE CULVERIN",.65f);return false;
      }
      if(!f.boss && kind==3 && f.haki<100){Announce("LAND HITS TO CHARGE YOUR FINISHER",.65f);return false;}
      if(!f.boss && kind==1&&f.stamina<18)return false;

      string clip;
      if(f.boss) clip=kind==0?"Punch":kind==1?"Heavy":kind==2?"Gatling":"Finisher";
      else clip=kind==0?(f.combo%2==0?"Punch":"Combo"):kind==1?"Heavy":kind==2?"Gatling":"Finisher";
      if(!f.HasClip(clip))clip="Punch";
      float native=f.ClipLength(clip);
      if(native<=0)native=.6f;
      float duration=native*(f.boss?BossTempo*.82f:1f);
      f.attackKind=kind;f.attackTime=0;f.hitApplied=false;f.attackOrigin=f.Position;f.attackDuration=Mathf.Clamp(duration,.3f,2.2f);
      f.impactFractions=CombatMotion.Contacts(f.boss,clip);f.impactIndex=0;
      f.impactAt=f.attackDuration*f.impactFractions[0];
      Vector3 toTarget=(f.boss?luffy:kaido).Position-f.Position;
      f.attackDirection=toTarget.sqrMagnitude>.001f?toTarget.normalized:f.root.transform.forward;
      f.root.transform.rotation=Quaternion.LookRotation(f.attackDirection);
      f.damage=kind==0?32:kind==1?68:kind==2?110:260;
      f.reach=kind==0?3.9f:kind==1?4.7f:kind==2?9.5f:13f;
      if(f.boss){
        f.damage=(kind==0?45:kind==1?82:kind==2?68:105)*BossPower;
        f.reach=kind==0?4.6f:kind==1?5.6f:kind==2?7.2f:6.5f;
        if(kind==3)f.reach=4.8f;
      } else {
        f.combo++;
        if(kind==1)f.stamina-=18;
        if(kind==2){f.haki-=25;f.specialCooldown=7;Announce("GUM-GUM  JET CULVERIN");fovKick=1;}
        if(kind==3){f.haki=0;Announce("GUM-GUM  KING COBRA",2);flash=.3f;shake=.55f;fovKick=1.4f;}
      }
      f.damage/=f.impactFractions.Length;
      f.Play(clip,Mathf.Max(.55f,native/f.attackDuration),true);
      return true;
    }

    void AttackTick(Fighter attacker,Fighter target,float dt) {
      if(attacker.attackTime<0)return;
      attacker.attackTime+=dt;
      if(!attacker.boss && attacker.attackTime<attacker.impactAt){
        float dist=(target.Position-attacker.Position).magnitude;
        if(dist>2.6f)attacker.Position+=attacker.attackDirection*dt*(attacker.attackKind>=2?7:4.4f);
      }
      while(attacker.impactFractions!=null && attacker.impactIndex<attacker.impactFractions.Length &&
            attacker.attackTime>=attacker.attackDuration*attacker.impactFractions[attacker.impactIndex]){
        int contact=attacker.impactIndex++;
        attacker.hitApplied=true;
        var p=target.Position+Vector3.up*(target.boss?2.2f:1.5f);
        bool inRange=CombatRules.InRange(attacker.Position,target.Position,attacker.reach);
        if(attacker.boss && bossMove==2)inRange=CombatRules.InRange(target.Position,warningPosition,4.6f);
        Color c=attacker.boss?ArenaEffects.Violet:ArenaEffects.Gold;
        if(attacker.attackKind==1)fx.Slash(attacker.Position+Vector3.up*1.4f+attacker.attackDirection*1.3f,attacker.attackDirection,c,attacker.boss?1.4f:1f);
        if(attacker.attackKind>=2){
          fx.Lightning(attacker.Position+Vector3.up*1.6f,p,c,attacker.boss?1.3f:1);
          fx.Ring(attacker.Position,1,c,.7f,7);
          if(contact==0 || attacker.attackKind==3)fx.Video(p,attacker.attackKind==3?2:1);
          if(attacker.attackKind>=3){fx.Cracks(target.Position,ArenaEffects.Red,2.6f);fx.Beam(attacker.Position+Vector3.up*1.4f,p,c,.14f);}
        }
        if(inRange)Hit(attacker,target);
        else {fx.Whoosh();fx.Burst(attacker.Position+attacker.attackDirection*2.2f+Vector3.up*1.4f,new Color(.7f,.72f,.8f),5,2);}
      }
      if(attacker.attackTime>=attacker.attackDuration){
        attacker.attackTime=-1;attacker.cooldown=attacker.boss?.35f:.07f;
        attacker.Play(attacker.boss?"Idle":"Idle");
      }
    }

    void Hit(Fighter from,Fighter target) {
      float damage=CombatRules.Damage(from.damage,target.guarding,target.invulnerable>0);
      Vector3 head=target.Position+Vector3.up*(target.boss?2.7f:1.9f);
      if(damage<=0){
        if(target.invulnerable>0)Popup(head,"EVADE",ArenaEffects.Cyan,20);
        return;
      }
      target.hp=Mathf.Max(0,target.hp-damage);
      target.hurtFlash=.35f;
      Popup(head,Mathf.RoundToInt(damage).ToString(),target.boss?ArenaEffects.Violet:ArenaEffects.Red,target.boss?30:34);
      if(target.guarding){
        target.stamina=Mathf.Max(0,target.stamina-28);blockedHits++;
        fx.Burst(target.Position+Vector3.up*1.6f,ArenaEffects.Cyan,14,4);fx.Guard();fx.Shield(target,ArenaEffects.Cyan,.4f);
        Popup(head+Vector3.up*.35f,"GUARD",ArenaEffects.Cyan,17);
      } else {
        if(!target.boss || from.attackKind>=2){
          target.stun=from.attackKind==0?.2f:.38f;target.attackTime=-1;target.Play("Hit",1,true);
        }
        target.Position+=from.attackDirection*(from.impactFractions!=null&&from.impactFractions.Length>1?.22f:from.attackKind>=1?1.2f:.35f);
        fx.Burst(target.Position+Vector3.up*(target.boss?2.4f:1.55f),from.boss?ArenaEffects.Violet:ArenaEffects.Gold,from.attackKind>=1?30:18,8);
      }
      if(!from.boss){
        dealtHits++;hits++;bestCombo=Mathf.Max(bestCombo,hits);
        comboExpire=2;comboWindow=2.2f;comboTime=comboWindow;
        from.haki=Mathf.Min(100,from.haki+12);
      } else {
        receivedHits++;luffy.haki=Mathf.Min(100,luffy.haki+7);
        if(target.guarding&&target.stamina<=0){target.guarding=false;target.stun=.7f;Announce("GUARD BROKEN",.9f);}
      }
      shake=cameraShake?(from.attackKind>=1?.42f:.16f):0f;
      flash=from.attackKind>=2?.4f:.09f;
      hitStop=from.impactFractions!=null&&from.impactFractions.Length>1?.035f:from.attackKind>=1?.1f:.04f;
      fx.Sound(from.attackKind>=1?1:0,from.attackKind>=2?1.15f:1f);
      if(target.hp<=0){target.Play("Down",1,true);fx.Ko();}
    }

    void Boss(float dt) {
      if(kaido.hp<=0)return;
      if(!enraged && kaido.hp<kaido.maxHp*.48f){
        enraged=true;roarTime=1.25f;
        kaido.Play("Roar",1.15f,true);fx.Roar();
        Announce("KAIDO  //  EMPEROR'S WRATH",2);
        fx.Burst(kaido.Position+Vector3.up*2.2f,ArenaEffects.Violet,44,11);
        fx.Lightning(kaido.Position+Vector3.up*2.4f,kaido.Position+Vector3.up*.5f,ArenaEffects.Violet,2);
        shake=cameraShake?.6f:0;flash=.35f;
      }
      if(roarTime>0){roarTime-=dt;kaido.Play("Roar",1.15f);return;}
      if(warningTime>0){
        warningTime-=dt;
        if(warning){warning.startColor=warning.endColor=Color.Lerp(ArenaEffects.Red,ArenaEffects.Gold,.5f+.5f*Mathf.Sin(Time.time*18));warning.widthMultiplier=.05f+.015f*Mathf.Sin(Time.time*10);}
        kaido.Play("Guard");kaido.Face(luffy.Position,dt*.3f);
        if(warningTime<=0){
          if(warning)Destroy(warning.gameObject);
          if(bossMove==1){Vector3 dash=warningPosition-kaido.Position;if(dash.magnitude>2.3f)kaido.Position=Vector3.MoveTowards(kaido.Position,warningPosition-dash.normalized*2.3f,4.4f);fx.Lightning(kaido.Position+Vector3.up*2,warningPosition+Vector3.up,ArenaEffects.Violet);}
          if(bossMove==2)fx.Cracks(warningPosition,ArenaEffects.Red,4.2f);
          Attack(kaido,bossMove==0?1:bossMove==1?2:3);
          think=enraged?.55f:1.05f;
        }
        return;
      }
      if(kaido.Busy)return;
      think-=dt;
      float d=(luffy.Position-kaido.Position).magnitude;
      if(d>4&&think>.25f)kaido.Move((luffy.Position-kaido.Position).normalized*(enraged?3.8f:2.9f)*(.6f+BossTempo*.4f),dt);
      else kaido.Play("Idle");
      if(think<=0){
        int maxMove=enraged?3:2;
        bossMove=UnityEngine.Random.Range(0,maxMove);
        warningPosition=bossMove==0?kaido.Position:luffy.Position;
        warningDuration=warningTime=(enraged?.86f:1.2f)/BossTempo;
        float radius=bossMove==2?4.6f:bossMove==1?5.6f:4.6f;
        warning=fx.Ring(warningPosition,radius,ArenaEffects.Red);
        Announce(bossMove==0?"CLUB SWEEP  //  EVADE OR GUARD":bossMove==1?"THUNDER BAGUA  //  DODGE":"CONQUEROR SLAM  //  LEAVE THE RING",warningDuration);
      }
    }

    void Separate() {
      var delta=kaido.Position-luffy.Position;delta.y=0;float d=delta.magnitude;
      if(d<2.2f){var direction=d>.001f?delta/d:Vector3.right;var push=direction*(2.2f-d)*.5f;luffy.Position-=push;kaido.Position+=push;}
    }

    void Finish() {
      if(mode==Mode.Result)return;
      mode=Mode.Result;resultTime=0;
      result=kaido.hp<=0?"EMPEROR DEFEATED":luffy.hp<=0?"NEVER GIVE UP":"TIME'S UP";
      Announce(result,5);
      if(warning)Destroy(warning.gameObject);
      if(kaido.hp<=0){
        luffy.Play("Victory",1,true);kaido.Play("Down",1,true);
        luffy.haki=0;fx.Video(kaido.Position+Vector3.up*2.4f,2);fx.Burst(luffy.Position+Vector3.up*1.6f,ArenaEffects.Gold,40,10);
        fx.Ring(luffy.Position,1.2f,ArenaEffects.Gold,.9f,12);
      } else if(luffy.hp<=0){
        luffy.Play("Down",1,true);kaido.Play("Victory",1,true);
        fx.Video(luffy.Position+Vector3.up*2,1);fx.Burst(luffy.Position+Vector3.up*1.6f,ArenaEffects.Violet,36,8);
      } else {
        luffy.Play("Taunt",1,true);kaido.Play("Taunt",1,true);
      }
      if(smoke){smoke=false;WriteSmoke();}
    }

    public void Popup(Vector3 world,string text,Color color,float size=24f) {
      if(!damageNumbers)return;
      if(popups.Count>36)popups.RemoveAt(0);
      popups.Add(new DamagePopup{world=world,text=text,color=color,age=0,life=1.05f,size=size});
    }

    public void CycleDifficulty() {
      difficulty=difficulty==Difficulty.Easy?Difficulty.Normal:difficulty==Difficulty.Normal?Difficulty.Hard:Difficulty.Easy;
      Title();
      Announce("DIFFICULTY  //  "+DifficultyName,1.4f);
    }

    void LateUpdate() {
      if(cameraRig==null||luffy==null)return;
      Vector3 center=(luffy.Position+kaido.Position)*.5f+Vector3.up*1.8f;
      float distance=Mathf.Clamp((luffy.Position-kaido.Position).magnitude*.55f+11,12.5f,19f)*zoom;
      float angle=orbit;
      if(mode==Mode.Title){center=new Vector3(1.0f,1.42f,0);distance=15f;angle=-16f+Mathf.Sin(Time.unscaledTime*.16f)*3.5f;}
      if(mode==Mode.Intro){angle=Mathf.Lerp(-22,0,Mathf.Clamp01(introTime/2.8f));distance=Mathf.Lerp(19,16.2f,Mathf.Clamp01(introTime/2.8f));}
      if(mode==Mode.Result){center=(luffy.Position+kaido.Position)*.5f+Vector3.up*1.8f;distance=Mathf.Lerp(16,14,Mathf.Clamp01(resultTime/4));}
      Vector3 desired=center+Quaternion.Euler(0,angle,0)*new Vector3(0,6.2f,-distance);
      if(mode==Mode.Fight||mode==Mode.Result){
        Vector3 axis=kaido.Position-luffy.Position;axis.y=0;
        if(axis.sqrMagnitude>.1f){
          Vector3 side=Vector3.Cross(Vector3.up,axis.normalized);
          if(Vector3.Dot(side,cameraSide)<0)side=-side;
          cameraSide=Vector3.Slerp(cameraSide,side,1-Mathf.Exp(-Time.unscaledDeltaTime*4)).normalized;
        }
        desired=center+Quaternion.Euler(0,orbit,0)*cameraSide*distance+Vector3.up*5.6f;
      }
      cameraRig.transform.position=Vector3.Lerp(cameraRig.transform.position,desired,1-Mathf.Exp(-Time.unscaledDeltaTime*5));
      if(mode!=Mode.Title){
        var p=cameraRig.transform.position;
        p.x=Mathf.Clamp(p.x,-38f,38f);p.z=Mathf.Clamp(p.z,-13.2f,11.6f);
        cameraRig.transform.position=p;
      }
      cameraRig.transform.LookAt(center);
      if(shake>0&&!paused&&cameraShake)cameraRig.transform.position+=UnityEngine.Random.insideUnitSphere*shake*.26f;
      float targetFov=45-fovKick*4f;
      cameraRig.fieldOfView=Mathf.Lerp(cameraRig.fieldOfView,targetFov,1-Mathf.Exp(-Time.unscaledDeltaTime*4));
    }

    IEnumerator Capture(string name="battle"){yield return new WaitForEndOfFrame();string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../Screenshots/"+name+".png"));Directory.CreateDirectory(Path.GetDirectoryName(path));ScreenCapture.CaptureScreenshot(path);}
    IEnumerator CaptureTitle(){yield return new WaitForSeconds(3);yield return Capture("title");}

    void MovementCheck(float dt) {
      movementTime+=dt;int stage=Mathf.FloorToInt(movementTime/1.6f);float t=movementTime-stage*1.6f;
      Vector3[] directions={Vector3.right,Vector3.forward,Vector3.left,Vector3.back};
      if(stage<4){luffy.Move(directions[stage]*4.8f,dt);if(t>.65f&&movementCapture!=stage){movementCapture=stage;StartCoroutine(Capture("walk-"+stage));}return;}
      luffy.Move(Vector3.zero,dt);movementCheck=false;mode=Mode.Intro;introTime=-100;
      StartCoroutine(Capture("walk-idle"));Debug.Log("ARENA_MOVEMENT_CHECK_COMPLETE");
    }

    void RunCombatChecks() {
      var passed=new List<string>();
      Action<bool,string> check=(ok,name)=>{if(!ok)throw new Exception("Combat scenario failed: "+name);passed.Add(name);};
      Begin(false);mode=Mode.Intro;luffy.Position=Vector3.zero;kaido.Position=new Vector3(3,0,0);
      check(Attack(luffy,0),"Player attack starts");
      float hp=kaido.hp;AttackTick(luffy,kaido,luffy.impactAt-.01f);check(kaido.hp==hp,"No damage during strike windup");
      AttackTick(luffy,kaido,.02f);check(kaido.hp<hp,"Timed contact deals damage");
      hp=kaido.hp;AttackTick(luffy,kaido,.1f);check(kaido.hp==hp,"One hit per attack");
      luffy.attackTime=-1;luffy.cooldown=0;kaido.Position=new Vector3(13,0,0);Attack(luffy,0);AttackTick(luffy,kaido,luffy.impactAt+.01f);check(kaido.hp==hp,"Out of range attack misses");
      luffy.attackTime=-1;luffy.cooldown=0;luffy.haki=25;kaido.Position=new Vector3(3,0,0);
      check(Attack(luffy,2)&&luffy.impactFractions.Length==4,"Gatling starts four preset contacts");
      hp=kaido.hp;float first=luffy.attackDuration*luffy.impactFractions[0];
      AttackTick(luffy,kaido,first+.01f);check(kaido.hp<hp&&luffy.impactIndex==1,"First Gatling strike connects at animation contact");
      hp=kaido.hp;AttackTick(luffy,kaido,luffy.attackDuration*(luffy.impactFractions[1]-luffy.impactFractions[0])+.01f);
      check(kaido.hp<hp&&luffy.impactIndex==2,"Second Gatling strike connects separately");
      kaido.damage=100;kaido.attackDirection=Vector3.left;hp=luffy.hp;luffy.invulnerable=1;Hit(kaido,luffy);check(luffy.hp==hp,"Dodge blocks incoming damage");
      luffy.invulnerable=0;luffy.guarding=true;Hit(kaido,luffy);check(Mathf.Approximately(luffy.hp,hp-22),"Guard receives 22 percent damage");check(luffy.stamina==72,"Guard spends stamina");
      luffy.attackTime=-1;luffy.cooldown=0;luffy.guarding=false;luffy.stamina=10;check(!Dodge(Vector3.back),"Dodge requires stamina");luffy.stamina=100;check(Dodge(Vector3.back)&&luffy.invulnerable>0,"Dodge grants invulnerability");luffy.dodge=0;luffy.invulnerable=0;
      luffy.specialCooldown=0;luffy.haki=24;check(!Attack(luffy,2),"Culverin requires 25 Haki");luffy.haki=25;check(Attack(luffy,2)&&luffy.haki==0,"Culverin spends Haki");luffy.attackTime=-1;luffy.cooldown=0;luffy.haki=100;check(Attack(luffy,3)&&luffy.haki==0,"Finisher spends full Haki");
      luffy.attackTime=-1;luffy.cooldown=0;luffy.Position=kaido.Position=Vector3.zero;check(Attack(luffy,0)&&luffy.attackDirection.sqrMagnitude>.9f,"Overlapping fighters keep a valid attack direction");Separate();check(Vector3.Distance(luffy.Position,kaido.Position)>2.19f,"Overlapping fighters separate");
      kaido.hp=0;Finish();check(mode==Mode.Result&&result=="EMPEROR DEFEATED","Victory state");
      Begin(false);check(luffy.hp==500&&kaido.hp==1250&&mode==Mode.Intro,"Rematch resets encounter");
      luffy.hp=0;Finish();check(result=="NEVER GIVE UP","Defeat state");
      Begin(false);roundTime=0;Finish();check(result=="TIME'S UP","Timeout state");
      File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath,"../../combat-scenarios.txt")),"PASS\n"+string.Join("\n",passed));
      Debug.Log("ARENA_SCENARIOS_PASS "+passed.Count);
      Title();if(Application.isBatchMode)Application.Quit();
    }

    void WriteSmoke() {
      string path=Path.GetFullPath(Path.Combine(Application.dataPath,"../../runtime-smoke.json"));
      File.WriteAllText(path,JsonUtility.ToJson(new SmokeReport{dealtHits=dealtHits,receivedHits=receivedHits,dodges=dodges,luffyHp=luffy.hp,kaidoHp=kaido.hp,seconds=elapsed,passed=dealtHits>0&&receivedHits>0&&dodges>0&&luffy.hp>=0&&kaido.hp>=0},true));
      Debug.Log("ARENA_RUNTIME_SMOKE_COMPLETE "+path);
      if(Application.isBatchMode)Application.Quit();
    }
    [Serializable]class SmokeReport{public int dealtHits,receivedHits,dodges;public float luffyHp,kaidoHp,seconds;public bool passed;}
    void OnDestroy(){Time.timeScale=1;}
 }
}
