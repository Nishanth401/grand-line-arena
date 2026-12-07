using UnityEngine;

namespace GrandLine {
 public class ArenaHUD:MonoBehaviour {
  public ArenaGame game;
  Font font;Texture2D pixel;GUIStyle text;
  readonly Color white=new Color(.93f,.94f,.95f),gold=new Color(.96f,.72f,.35f),cyan=new Color(.42f,.86f,.94f),muted=new Color(.52f,.59f,.69f),panel=new Color(.025f,.04f,.065f,.92f);

  void Awake(){
   font=Resources.Load<Font>("UI/Display");
   if(!font)font=Font.CreateDynamicFontFromOSFont("Arial",18);
   pixel=Texture2D.whiteTexture;
  }

  void Box(float x,float y,float w,float h,Color c){GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),pixel);GUI.color=Color.white;}
  void Label(string s,float x,float y,float w,float h,int size,Color color,TextAnchor align=TextAnchor.MiddleLeft,FontStyle weight=FontStyle.Normal){text=new GUIStyle(GUI.skin.label){font=font,fontSize=size,fontStyle=weight,alignment=align,wordWrap=true};text.normal.textColor=color;GUI.Label(new Rect(x,y,w,h),s,text);}
  bool Button(string label,float x,float y,float w,bool primary=false,float h=46,bool enabled=true){var r=new Rect(x,y,w,h);bool hover=enabled&&r.Contains(Event.current.mousePosition);Box(x,y,w,h,!enabled?new Color(.06f,.07f,.09f,.7f):primary?(hover?Color.white:gold):(hover?new Color(.16f,.20f,.27f):panel));if(!primary){Box(x,y,w,1,new Color(.35f,.39f,.44f));Box(x,y,3,h,enabled?gold:new Color(.30f,.32f,.36f));}Label(label,x+16,y,w-32,h,17,!enabled?muted:primary?panel:white);return enabled&&GUI.Button(r,GUIContent.none,GUIStyle.none);}
  void Bar(float x,float y,float w,float ratio,Color c,float height=13){Box(x,y,w,height,new Color(.12f,.16f,.22f));Box(x,y,w*Mathf.Clamp01(ratio),height,c);}
  void GhostBar(float x,float y,float w,float live,float ghost,Color c,float height=13){
   Box(x,y,w,height,new Color(.12f,.16f,.22f));
   Box(x,y,w*Mathf.Clamp01(ghost),height,new Color(.78f,.30f,.20f,.72f));
   Box(x,y,w*Mathf.Clamp01(live),height,c);
  }
  void Pill(string s,float x,float y,float w,Color c){
   Box(x,y,w,26,new Color(.02f,.03f,.05f,.78f));Box(x,y,3,26,c);
   Label(s,x+12,y,w-16,26,13,c,TextAnchor.MiddleLeft,FontStyle.Bold);
  }

  void OnGUI(){
   if(game==null||game.luffy==null)return;
   GUI.matrix=Matrix4x4.TRS(Vector3.zero,Quaternion.identity,new Vector3(Screen.width/1440f,Screen.height/900f,1));
   if(game.mode==ArenaGame.Mode.Title){Title();if(game.settings)Settings();return;}
   Hud();
   LowHealth();
   if(game.mode==ArenaGame.Mode.Intro){
    Box(0,0,1440,45,Color.black);Box(0,820,1440,80,Color.black);
    Label("THE EMPEROR  &  THE STRAW HAT",0,650,1440,40,20,gold,TextAnchor.MiddleCenter);
    Label("LUFFY  VS  KAIDO",0,685,1440,65,48,white,TextAnchor.MiddleCenter,FontStyle.Bold);
    Pill("DIFFICULTY  /  "+game.DifficultyName,600,44,240,game.DifficultyName=="HARD"?ArenaEffects.Red:gold);
   }
   if(game.bannerTime>0&&game.mode==ArenaGame.Mode.Fight){
    Box(390,208,660,40,new Color(.02f,.03f,.05f,.78f));
    Box(390,208,3,40,gold);
    Label(game.banner,390,208,660,40,18,gold,TextAnchor.MiddleCenter,FontStyle.Bold);
   }
   if(game.mode==ArenaGame.Mode.Fight||game.mode==ArenaGame.Mode.Result){
    Combo();
    if(game.demo)Pill("CINEMATIC AUTO BATTLE",600,754,240,gold);
    Popups();
   }
   if(game.mode==ArenaGame.Mode.Result)Result();
   if(game.paused)Pause();
   if(game.help&&!game.settings)Help();
   if(game.settings)Settings();
   if(game.flash>0)Box(0,0,1440,900,new Color(1,.83f,.55f,game.flash*.3f));
  }

  void Title(){
   Box(0,0,1440,58,new Color(.02f,.03f,.05f,.88f));
   Label("GRAND LINE  /  ARENA",45,0,700,58,17,gold,TextAnchor.MiddleLeft,FontStyle.Bold);
   Label("ONE PIECE  •  FAN GAME",1040,0,350,58,13,muted,TextAnchor.MiddleRight);
   Box(50,140,590,548,new Color(.02f,.035f,.055f,.91f));Box(50,140,4,548,gold);
   Label("EPISODE 01     /     WAREHOUSE SHOWDOWN",82,166,460,34,14,gold);
   Label("BREAK THE\nEMPEROR",78,204,490,175,62,white,TextAnchor.MiddleLeft,FontStyle.Bold);
   Label("MONKEY D. LUFFY   VS   KAIDO",82,382,450,35,18,gold,TextAnchor.MiddleLeft,FontStyle.Bold);
   Label("Snakeman speed. Conqueror's Haki.\nOne arena. One impossible opponent.",82,434,440,70,19,muted);
   bool live=!game.help&&!game.settings;
   if(Button("ENTER THE ARENA     →",82,528,440,true,46,live))game.Begin(false);
   if(Button("WATCH THE BATTLE",82,586,285,false,46,live))game.Begin(true);
   if(Button("CONTROLS",382,586,188,false,46,live))game.help=!game.help;
   if(Button("SETTINGS",82,634,285,false,46,live))game.settings=true;
   if(Button("DIFFICULTY  /  "+game.DifficultyName,382,634,248,false,46,live))game.CycleDifficulty();
   Box(750,632,660,192,new Color(.02f,.035f,.055f,.82f));Box(750,632,3,192,gold);
   Label("GEAR 4  /  SNAKEMAN",772,642,300,26,15,gold,TextAnchor.MiddleLeft,FontStyle.Bold);
   Label("HYBRID  /  KING OF BEASTS",1042,642,320,26,15,new Color(.8f,.58f,1),TextAnchor.MiddleRight,FontStyle.Bold);
   Box(750,676,660,1,new Color(.35f,.39f,.44f));
   Label("CONTROLS",772,686,300,26,14,gold,TextAnchor.MiddleLeft,FontStyle.Bold);
   Label("WASD / STICK  MOVE       J / A  COMBO       K / X  HEAVY\nSPACE / B  DODGE         SHIFT / LB  GUARD       C  ORBIT CAMERA\nE  JET CULVERIN (25 HAKI)       Q  KING COBRA (100 HAKI)\nESC / START  PAUSE       F1  HELP       M  AUDIO",772,716,620,82,14,white);
   Box(0,824,1440,76,panel);
   Label("ENTER  START",50,830,300,30,16,gold,TextAnchor.MiddleLeft,FontStyle.Bold);
   Label("Built from your Blender characters, preset mocap, environment and effect videos.",50,860,1120,22,12,muted);
   if(game.help&&!game.settings)Help();
  }

  void Hud(){
   Box(35,28,560,120,panel);Box(845,28,560,120,panel);Box(35,28,4,120,gold);Box(1401,28,4,120,new Color(.65f,.39f,.88f));
   Label("MONKEY D. LUFFY",55,38,430,33,24,white,TextAnchor.MiddleLeft,FontStyle.Bold);
   Label(game.enraged?"GEAR 4 / SNAKEMAN":"GEAR 4 / SNAKEMAN",55,70,430,25,12,gold);
   Label("KAIDO",865,38,520,33,24,white,TextAnchor.MiddleRight,FontStyle.Bold);
   Label(game.enraged?"PHASE 02 / EMPEROR'S WRATH":"PHASE 01 / KING OF BEASTS",865,70,520,25,12,new Color(.8f,.58f,1),TextAnchor.MiddleRight);
   GhostBar(55,105,520,game.luffy.hp/game.luffy.maxHp,game.healthGhostLuffy/game.luffy.maxHp,new Color(.93f,.64f,.28f),16);
   GhostBar(865,105,520,game.kaido.hp/game.kaido.maxHp,game.healthGhostKaido/game.kaido.maxHp,new Color(.65f,.39f,.88f),16);
   Label(Mathf.CeilToInt(game.luffy.hp)+" / "+Mathf.CeilToInt(game.luffy.maxHp),55,123,520,18,11,muted);
   Label(Mathf.CeilToInt(game.kaido.hp)+" / "+Mathf.CeilToInt(game.kaido.maxHp),865,123,520,18,11,muted,TextAnchor.MiddleRight);
   Box(605,28,230,120,new Color(.015f,.025f,.04f,.85f));
   Label(Mathf.CeilToInt(game.roundTime).ToString("000"),605,34,230,65,45,white,TextAnchor.MiddleCenter,FontStyle.Bold);
   Label("WAREHOUSE / 01",605,100,230,24,11,gold,TextAnchor.MiddleCenter);
   Label("DIFFICULTY  "+game.DifficultyName,605,120,230,20,10,muted,TextAnchor.MiddleCenter);

   Box(35,790,1370,94,panel);Box(35,790,3,94,gold);
   Label("HAKI",55,797,90,24,13,gold,TextAnchor.MiddleLeft,FontStyle.Bold);
   Bar(110,804,230,game.luffy.haki/100,gold,10);
   Label(Mathf.FloorToInt(game.luffy.haki)+"%",348,797,60,25,12,gold);
   Label("STAMINA",55,831,90,20,10,muted,TextAnchor.MiddleLeft,FontStyle.Bold);
   Bar(145,836,195,game.luffy.stamina/100,new Color(.32f,.76f,.72f),7);
   Skill("J","QUICK",433);
   Skill("K","HEAVY",576);
   Skill("E",game.luffy.specialCooldown>0?"CULVERIN "+Mathf.CeilToInt(game.luffy.specialCooldown)+"s":"CULVERIN · 25",719);
   Skill("Q",game.luffy.haki>=100?"KING COBRA READY":"KING COBRA · 100",932);
   Label("SPACE   DODGE\nSHIFT    GUARD",1190,797,190,48,12,white);
   Label("WASD MOVE   /   C ORBIT CAMERA   /   ESC PAUSE   /   F1 CONTROLS   /   M AUDIO",35,861,1370,20,11,muted,TextAnchor.MiddleCenter);
  }

  void Skill(string key,string name,float x){
   bool ready=key=="Q"?game.luffy.haki>=100:key=="E"?game.luffy.haki>=25&&game.luffy.specialCooldown<=0:true;
   Box(x,806,30,30,ready?new Color(.24f,.30f,.38f):new Color(.13f,.15f,.19f));
   Box(x,806,30,2,ready?gold:new Color(.35f,.38f,.44f));
   Label(key,x,806,30,30,15,ready?gold:muted,TextAnchor.MiddleCenter,FontStyle.Bold);
   Label(name,x+38,800,175,44,11,ready?white:muted);
  }

  void Combo(){
   if(game.hits<=1)return;
   float pop=Mathf.Clamp01(game.comboTime/game.comboWindow);
   Label(game.hits.ToString("00"),58,316,150,84,68,new Color(1,.78f,.34f),TextAnchor.MiddleLeft,FontStyle.Bold);
   Label("HIT COMBO",62,396,170,26,14,white,TextAnchor.MiddleLeft,FontStyle.Bold);
   Bar(62,425,150,pop,gold,4);
  }

  void Popups(){
   if(game.cameraRig==null)return;
   for(int i=0;i<game.popups.Count;i++){
    var p=game.popups[i];
    Vector3 sp=game.cameraRig.WorldToScreenPoint(p.world);
    if(sp.z<=0)continue;
    float frac=Mathf.Clamp01(p.age/p.life);
    float x=sp.x/Screen.width*1440f,y=(Screen.height-sp.y)/Screen.height*900f-frac*46f;
    float scale=1.25f-frac*.35f;
    Color c=p.color;c.a=1-Mathf.Clamp01((frac-.55f)/.45f);
    int size=Mathf.RoundToInt(p.size*scale);
    Label(p.text,x-120,y-26,240,52,size,c,TextAnchor.MiddleCenter,FontStyle.Bold);
   }
  }

  void LowHealth(){
   float missing=1-Mathf.Clamp01(game.luffy.hp/game.luffy.maxHp);
   if(missing<.62f)return;
   float a=(missing-.62f)/.38f;
   float pulse=.55f+.45f*Mathf.Sin(Time.unscaledTime*4.2f);
   Color red=new Color(.75f,.05f,.08f,a*.34f*pulse);
   Box(0,0,1440,26,red);Box(0,874,1440,26,red);Box(0,0,26,900,red);Box(1414,0,26,900,red);
   if(a>.6f&&game.mode==ArenaGame.Mode.Fight)Label("LOW HEALTH",600,742,240,26,13,new Color(1,.5f,.5f,a),TextAnchor.MiddleCenter,FontStyle.Bold);
  }

  void Result(){
   Box(0,0,1440,900,new Color(.01f,.02f,.04f,.7f));
   Box(405,238,630,400,panel);Box(405,238,630,3,gold);
   Label("BATTLE COMPLETE",430,266,580,30,14,gold,TextAnchor.MiddleCenter);
   Label(game.result,430,308,580,65,38,white,TextAnchor.MiddleCenter,FontStyle.Bold);
   Label("BEST COMBO  "+game.bestCombo+"     /     TIME  "+Mathf.FloorToInt(game.elapsed)+"s\nDODGES  "+game.dodges+"     /     HITS LANDED  "+game.dealtHits,445,390,550,70,18,muted,TextAnchor.MiddleCenter);
   if(Button("REMATCH",445,504,260,true,46,!game.settings))game.Begin(game.demo);
   if(Button("MAIN MENU",725,504,270,false,46,!game.settings))game.Title();
   if(Button("SETTINGS",445,562,550,false,46,!game.settings))game.settings=true;
  }

  void Pause(){
   Box(0,0,1440,900,new Color(.01f,.02f,.04f,.82f));
   Box(480,200,480,480,panel);Box(480,200,480,3,gold);
   Label("BATTLE PAUSED",480,218,480,64,38,white,TextAnchor.MiddleCenter,FontStyle.Bold);
   if(Button("RESUME",510,306,420,true,46,!game.help&&!game.settings)){game.paused=false;Time.timeScale=1;}
   if(Button("RESTART FIGHT",510,364,420,false,46,!game.help&&!game.settings))game.Begin(game.demo);
   if(Button("CONTROLS",510,422,420,false,46,!game.help&&!game.settings)){game.help=true;}
   if(Button("SETTINGS",510,480,420,false,46,!game.help&&!game.settings)){game.settings=true;}
   if(Button("MAIN MENU",510,538,420,false,46,!game.help&&!game.settings)){Time.timeScale=1;game.Title();}
   Label("ESC  RESUME",510,600,420,24,12,muted,TextAnchor.MiddleCenter);
  }

  void Help(){
   Box(250,160,940,580,new Color(.02f,.035f,.06f,.98f));Box(250,160,4,580,gold);
   Label("HOW TO BREAK AN EMPEROR",290,184,860,60,30,gold,TextAnchor.MiddleLeft,FontStyle.Bold);
   Label("WASD / LEFT STICK  Move around the arena       C / MOUSE  Orbit camera\nJ / LEFT CLICK / PAD A  Quick combo       K / RIGHT CLICK / PAD X  Heavy strike\nSPACE / PAD B  Dodge (24 stamina)       SHIFT / LB  Hold guard\nE / PAD Y  Jet Culverin (25 Haki)       Q / RB  King Cobra (100 Haki)\nESC / START  Pause       R  Rematch after battle       M  Toggle audio",290,264,850,220,20,white);
   Label("Land hits to build Haki. Dodge when Kaido's warning ring flashes.\nGuard reduces damage, but costs stamina. At half health, Kaido\nenters Emperor's Wrath and attacks faster. Keep moving, keep comboing.",290,494,850,110,19,muted);
   if(Button("GOT IT",290,626,850,true,46,!game.settings))game.help=false;
  }

  void Settings(){
   Box(0,0,1440,900,new Color(.01f,.02f,.04f,.86f));
   Box(420,180,600,540,new Color(.02f,.035f,.06f,.99f));Box(420,180,600,3,gold);
   Label("SETTINGS",450,202,540,44,28,white,TextAnchor.MiddleLeft,FontStyle.Bold);
   Label("MUSIC VOLUME",450,272,320,28,13,gold);
   Label(Mathf.RoundToInt(game.musicVolume*100)+"%",1000,272,90,28,13,white,TextAnchor.MiddleRight);
   VolumeBar(450,302,520,game.musicVolume,v=>{game.musicVolume=v;game.ApplyAudio();});
   Label("EFFECTS VOLUME",450,348,320,28,13,gold);
   Label(Mathf.RoundToInt(game.sfxVolume*100)+"%",1000,348,90,28,13,white,TextAnchor.MiddleRight);
   VolumeBar(450,378,520,game.sfxVolume,v=>{game.sfxVolume=v;game.ApplyAudio();});
   if(Button((game.cameraShake?"ON   ":"OFF  ")+"CAMERA SHAKE",450,428,250))game.cameraShake=!game.cameraShake;
   if(Button((game.damageNumbers?"ON   ":"OFF  ")+"DAMAGE NUMBERS",720,428,250))game.damageNumbers=!game.damageNumbers;
   if(Button("DIFFICULTY  /  "+game.DifficultyName,450,480,520))game.CycleDifficulty();
   if(Button("CLOSE",450,572,520,true))game.settings=false;
  }

  void VolumeBar(float x,float y,float w,float value,System.Action<float> set){
   Box(x,y,w,22,new Color(.10f,.13f,.19f));
   Box(x,y,w*value,22,gold);
   Box(x+w*value-2,y-3,4,28,Color.white);
   var r=new Rect(x,y-4,w,30);
   if(GUI.Button(r,GUIContent.none,GUIStyle.none))
    set(Mathf.Clamp01((Event.current.mousePosition.x-x)/w));
  }
 }
}
