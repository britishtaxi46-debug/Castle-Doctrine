using System;
using Sandbox.Network;

public sealed partial class Farmer : Component
{
    [Sync(SyncFlags.FromHost)] public int Seat { get; set; }
    [Sync(SyncFlags.FromHost)] public bool Ready { get; set; }
    [Sync(SyncFlags.FromHost)] public int Job { get; set; }
    [Sync(SyncFlags.FromHost)] public int PlanId { get; set; } = -1;
    [Sync(SyncFlags.FromHost)] public int PlanSlot { get; set; }
    [Sync(SyncFlags.FromHost)] public int Balance { get; set; }
    [Sync(SyncFlags.FromHost)] public int Level { get; set; } = 1;
    [Sync(SyncFlags.FromHost)] public int Primary { get; set; }
    [Sync(SyncFlags.FromHost)] public int Side { get; set; } = 1;
    [Sync(SyncFlags.FromHost)] public int Melee { get; set; } = 2;
    [Sync(SyncFlags.FromHost)] public int Hp { get; set; } = 100;
    [Sync(SyncFlags.FromHost)] public int Armor { get; set; }
    [Sync(SyncFlags.FromHost)] public float Bleed { get; set; }
    [Sync(SyncFlags.FromHost)] public bool Dead { get; set; }
    [Sync(SyncFlags.FromHost)] public float Help { get; set; }
    [Sync(SyncFlags.FromHost)] public bool SelfAvailable { get; set; }
    [Sync(SyncFlags.FromHost)] public int Revives { get; set; }
    [Sync(SyncFlags.FromHost)] public int Kills { get; set; }
    [Sync(SyncFlags.FromHost)] public float Ability { get; set; }
    [Sync(SyncFlags.FromHost)] public int Grenades { get; set; }
    [Sync(SyncFlags.FromHost)] public int A { get; set; }
    [Sync(SyncFlags.FromHost)] public int B { get; set; }
    [Sync(SyncFlags.FromHost)] public int C { get; set; }
    [Sync(SyncFlags.FromHost)] public int Upgrades { get; set; }
    [Sync(SyncFlags.FromHost)] public string Cause { get; set; } = "";
    [Sync(SyncFlags.FromHost)] public Vector3 Ping { get; set; }
    [Sync(SyncFlags.FromHost)] public float PingTime { get; set; }
    [Sync(SyncFlags.FromHost)] public float Snared { get; set; }
    public bool Standing => !Dead && Hp>0;
    public string NameTag => Network.Owner?.DisplayName??GameObject.Name;
    public FarmMatch Farm => Scene.GetAllComponents<FarmMatch>().First();
    public PlayerController Pc => Components.Get<PlayerController>();
    public float Stamina=100;
    public bool Paused,DebugInfo;
    public float Protected,NextUse;
    int downs;
    float lastHit,useUntil,nextHold,assistTime,pingDelay;
    bool configured;
    protected override void OnStart()
    {
        if(IsProxy) return;
        ApplyView();
    }
    bool viewSet;
    void ApplyView()
    {
        var s=Farm.Save;
        if(s==null)return;
        viewSet=true;
        Pc.ThirdPerson=s.Third;
        Pc.UseFovFromPreferences=false;
        Pc.ToggleCameraModeButton="";
        Pc.CameraOffset=new(138,s.Left?-24:24,9);
    }
    public void Configure()
    {
        var s=Farm.Save;
        SelectKit(s.Job,s.Level(s.Job),s.Coins,s.Kit[0],s.Kit[1],s.Kit[2],s.Skills[s.Job*3],s.Skills[s.Job*3+1],s.Skills[s.Job*3+2],s.Mods[s.Kit[0]]);
        configured=true;
    }
    [Rpc.Host(NetFlags.OwnerOnly)]
    void SelectKit(int j,int level,int money,int one,int two,int three,int a,int b,int c,int mods)
    {
        var f=Farm;
        if(Ready || (f.Phase!=Season.Lobby && (f.Phase is not (Season.Prep or Season.Planning) || configuredHost))) return;
        if(j<0 || j>4 || level<1 || level>30 || money<0 || a<0 || b<0 || c<0 || Math.Max(a,Math.Max(b,c))>5 || a*(a+1)+b*(b+1)+c*(c+1)>2*(level-1)) return;
        int i=0;
        foreach(int id in new[]{one,two,three}) if(id<0 || id>=f.Rules.Guns.Length || f.Rules.Guns[id].Slot!=i++) return;
        Job=j; Level=level; Balance=money; Primary=one; Side=two; Melee=three; A=a; B=b; C=c; Upgrades=Math.Clamp(mods,0,4);
        configuredHost=true;
        if(f.Active) Restore(true);
    }
    bool configuredHost;
    [Rpc.Host(NetFlags.OwnerOnly)]
    public void Vote()
    {
        if(Farm.Phase is Season.Lobby or Season.Planning or Season.Prep or Season.Won or Season.Lost) Ready=!Ready;
    }
    [Rpc.Host(NetFlags.OwnerOnly)]
    public void Order(int id,int slot)
    {
        var f=Farm;
        if(f.Phase!=Season.Planning || Ready) return;
        if(id==-1){PlanId=-1;return;}
        if(id<0 || id>=f.Rules.Plans.Length || slot<0 || slot>=8 || f.Team.Any(x=>x!=this && x.PlanId>=0 && x.PlanSlot==slot)) return;
        var p=f.Rules.Plans[id];
        int used=f.Points-(PlanId<0?0:f.Rules.Plans[PlanId].Points);
        if(used+p.Points>12 || p.Price>Balance) return;
        PlanId=id;PlanSlot=slot;
    }
    public void StartRun()
    {
        Kills=Revives=0;
        var cost=PlanId<0?0:Farm.Rules.Plans[PlanId].Price;
        Balance-=cost;
        if(Job==1) Farm.Traps+=C;
        if(Job==2) Farm.Scrap+=C;
        Charge(Farm.Run,cost);
    }
    [Rpc.Owner(NetFlags.HostOnly)]
    void Charge(string run,int amount)
    {
        var s=Farm.Save;
        if(s.Run==run) return;
        s.Run=run;s.Paid=0;s.Won=false;s.Coins=Math.Max(0,s.Coins-amount);s.Store();
    }
    [Rpc.Owner(NetFlags.HostOnly)]
    public void Pay(string run,int night,int total,bool win)
    {
        var s=Farm.Save;
        if(s.Run!=run){s.Run=run;s.Paid=0;s.Won=false;}
        int delta=Math.Max(0,total-s.Paid);
        s.Paid+=delta;s.Coins+=delta;s.XP[Job]+=2*delta;
        s.Highest=Math.Max(s.Highest,s.Level(Job));
        if(win && !s.Won){s.Won=true;s.Wins++;s.Unlocked=Math.Min(Farm.Rules.Difficulties.Length-1,Math.Max(s.Unlocked,Farm.Difficulty+1));}
        if(Farm.Endless) s.Best[Farm.Difficulty]=Math.Max(s.Best[Farm.Difficulty],night);
        s.Store();
    }
    [Rpc.Owner(NetFlags.HostOnly)]
    void ReturnTo(Vector3 pos){ WorldPosition=pos; }
    public void Pull(Vector3 pos)=>ReturnTo(pos);
    public void Restore(bool reset)
    {
        if(reset || !Standing)
        {
            Hp=Job==4?120+A*5:100; Armor=Job==4?35:0;
            ReturnTo(Farm.Pos("Spawn",Seat));
            Refill(true);Ability=0;Grenades=Job==3?5+B:2;
        }
        SelfAvailable=Farm.Team.Count()==1; downs=0; Dead=false; Bleed=Help=Snared=0; Protected=Time.Now+4;
    }
    public void Hurt(int amount,string cause)
    {
        if(!Networking.IsHost || !Farm.Active || Dead || Time.Now<Protected || amount<=0) return;
        if(amount>=15){Help=0;lastHit=Time.Now;}
        if(Hp<=0){Bleed=Math.Max(.01f,Bleed-amount*.23f);return;}
        int absorbed=Math.Min(Armor,amount); Armor-=absorbed;
        Hp=Math.Max(0,Hp-amount+absorbed);
        if(Hp>0) return;
        Cause=cause; Bleed=Math.Max(15,45-downs++*10); Help=0;
        if(Farm.Team.Count()>1) SelfAvailable=false;
    }
    public Farmer Patient => Farm.Team.Where(x=>x!=this && !x.Standing && !x.Dead && x.WorldPosition.Distance(WorldPosition)<105).OrderBy(x=>x.WorldPosition.Distance(WorldPosition)).FirstOrDefault();
    public FarmUnit Nearby => Scene.GetAllComponents<FarmUnit>().Where(u=>u.Interactive && u.WorldPosition.Distance(WorldPosition+Vector3.Up*36)<112).OrderBy(u=>u.WorldPosition.Distance(WorldPosition+Vector3.Up*36)).FirstOrDefault();
    public void HostTick(FarmMatch f)
    {
        float dt=Time.Delta;
        Ability=Math.Max(0,Ability-dt); Snared=Math.Max(0,Snared-dt); PingTime=Math.Max(0,PingTime-dt);
        if(Dead) return;
        var d=WorldPosition-f.Pos("Boundary");
        var bounds=f.Mark("Boundary").Size;
        if(Math.Abs(d.x)>bounds.x || Math.Abs(d.y)>bounds.y || d.z< -65) ReturnTo(f.Pos("Spawn",Seat));
        if(f.Team.Count()>1) SelfAvailable=false;
        if(Hp<=0)
        {
            Bleed-=dt;
            if(Bleed<=0){Dead=true;Help=0;return;}
            if(Time.Now>assistTime) Help=0;
        }
        ReloadTick();
        if(useUntil<Time.Now || Time.Now-lastHit<.4f) return;
        var patient=Standing?Patient:SelfAvailable?this:null;
        if(patient!=null && Time.Now-patient.lastHit>.4f)
        {
            patient.assistTime=Time.Now+.13f;
            patient.Help+=dt*(Job==2?1.35f+B*.1f:1);
            if(patient.Help>=f.Rules.Revive)
            {
                patient.Hp=Job==2?45:30; patient.Bleed=patient.Help=0;patient.Protected=Time.Now+4;
                if(patient==this) SelfAvailable=false; else Revives++;
                useUntil=0;
            }
        }
        else if(Standing && Time.Now>NextUse)
        {
            Nearby?.Use(this); NextUse=Time.Now+.48f;
        }
    }
    [Rpc.Host(NetFlags.OwnerOnly)]
    void Hold(){ if(Farm.Active && !Dead) useUntil=Time.Now+.16f; }
    [Rpc.Host(NetFlags.OwnerOnly)]
    void Signal()
    {
        if(!Farm.Active || Dead || Time.Now<pingDelay) return;
        pingDelay=Time.Now+1;
        Ping=Standing?Scene.Trace.Ray(Pc.EyePosition,Pc.EyePosition+Pc.EyeAngles.Forward*1800).IgnoreGameObjectHierarchy(GameObject).Run().EndPosition:WorldPosition;
        PingTime=6;
    }
    protected override void OnUpdate()
    {
        if(Pc.Renderer.IsValid()) Pc.Renderer.Enabled=!Dead;
        if(IsProxy) return;
        var f=Farm;
        if(!viewSet) ApplyView();
        if(!configured && f.Phase is Season.Lobby or Season.Planning or Season.Prep) Configure();
        if(f.Phase is Season.Won or Season.Lost) configured=false;
        if(!f.Active) Paused=false;
        if(f.Active && Input.Pressed("Menu")) Paused=!Paused;
        bool play=f.Active && !Paused && !Dead;
        Pc.UseInputControls=play && Snared<=0;Pc.UseLookControls=play;Pc.UseCameraControls=play;
        if(!play) return;
        var s=f.Save;
        if(Input.Pressed("View")){Pc.ThirdPerson=s.Third=!Pc.ThirdPerson;s.Store();}
        if(Input.Pressed("Flashlight")){s.Left=!s.Left;Pc.CameraOffset=new(138,s.Left?-24:24,9);s.Store();}
        if(Input.Pressed("Score")) DebugInfo=!DebugInfo;
        if(Input.Pressed("Slot0") && f.Phase==Season.Prep) Vote();
        if(Input.Pressed("Slot6")) Signal();
        if(Input.Down("Use") && Time.Now>nextHold){Hold();nextHold=Time.Now+.09f;}
        bool sprint=Standing && Input.Down("Run") && Stamina>0;
        Stamina=Math.Clamp(Stamina+Time.Delta*(sprint?-17:Input.Down("Run")?0:14),0,100);
        float speed=f.EventName=="Flooding" && Math.Abs(WorldPosition.x-f.Pos("Flood").x)<240?.62f:1;
        Pc.WalkSpeed=Standing?157*speed:34;Pc.RunSpeed=sprint?290*speed:Pc.WalkSpeed;Pc.DuckedSpeed=Standing?85:32;Pc.JumpSpeed=Standing?300:0;
        Pc.LookSensitivity=s.Sensitivity*(Input.Down("Attack2")?.68f:1);
        if(Standing) CombatInput();
    }
}
