using System;
using Sandbox.Network;

public enum Season { Menu, Lobby, Planning, Prep, Night, Shields, Hull, Core, Won, Lost }
public sealed class FarmMatch : Component
{
    [Property] public string RulesPath { get; set; }
    [Property] public string FarmerPath { get; set; }
    public FarmRules Rules { get; private set; }
    [Sync(SyncFlags.FromHost)] public Season Phase { get; set; }
    [Sync(SyncFlags.FromHost)] public int Night { get; set; }
    [Sync(SyncFlags.FromHost)] public int Difficulty { get; set; }
    [Sync(SyncFlags.FromHost)] public bool Endless { get; set; }
    [Sync(SyncFlags.FromHost)] public float Clock { get; set; }
    [Sync(SyncFlags.FromHost)] public int Coins { get; set; }
    [Sync(SyncFlags.FromHost)] public int Ships { get; set; }
    [Sync(SyncFlags.FromHost)] public int Wood { get; set; }
    [Sync(SyncFlags.FromHost)] public int Scrap { get; set; }
    [Sync(SyncFlags.FromHost)] public int Traps { get; set; }
    [Sync(SyncFlags.FromHost)] public string Run { get; set; }
    [Sync(SyncFlags.FromHost)] public string EventName { get; set; } = "";
    [Sync(SyncFlags.FromHost)] public string Warning { get; set; } = "";
    [Sync(SyncFlags.FromHost)] public float Stress { get; set; }
    [Sync(SyncFlags.FromHost)] public float Budget { get; set; }
    [Sync(SyncFlags.FromHost)] public string Pace { get; set; } = "";
    [Sync(SyncFlags.FromHost)] public string LastSpawn { get; set; } = "";
    public FarmMarker[] Marks;
    public IEnumerable<Farmer> Team => Scene.GetAllComponents<Farmer>();
    public IEnumerable<FarmUnit> Units => Scene.GetAllComponents<FarmUnit>().Where(x=>x.IsValid() && x.Hp>0);
    public Farmer Local => Team.FirstOrDefault(x=>!x.IsProxy);
    public Tier Tier => Rules.Difficulties[Difficulty];
    public int Count => Math.Max(1,Team.Count(p=>!p.Dead));
    public bool Fighting => Phase is Season.Night or Season.Shields or Season.Hull or Season.Core;
    public new bool Active => Fighting || Phase==Season.Prep;
    public bool Powered => EventName!="Blackout" && Units.Any(u=>u.Kind=="Generator");
    public int Points => Team.Where(p=>p.PlanId>=0).Sum(p=>Rules.Plans[p.PlanId].Points);
    public FarmMarker Mark(string k,int i=0) => Marks.First(x=>x.Kind==k && x.Index==i);
    public IEnumerable<FarmMarker> All(string k) => Marks.Where(x=>x.Kind==k);
    public Vector3 Pos(string k,int i=0) => Mark(k,i).WorldPosition;
    public FarmProfile Save;
    public HarvestDirector Director;
    GameObject template;
    float tick;
    int nightShips;
    bool solo;
    protected override void OnStart()
    {
        Rules=FarmRules.Resolve(RulesPath);
        Marks=Scene.GetAllComponents<FarmMarker>().ToArray();
        template=GameObject.GetPrefab(FarmerPath);
        Save=FarmProfile.Load(Rules);
        Director=new HarvestDirector(this);
        UpdateScenery();
        foreach(var issue in Issues()) Log.Warning(issue);
        // Arrived here from the menu's map picker: finish the Play click.
        if(PendingHost is int pending){ PendingHost=null; Host(pending); }
    }

    // ---- Maps ----
    /// <summary>Privacy to host with once the chosen map's scene has loaded.</summary>
    public static int? PendingHost;
    static readonly FarmMap[] fallbackMaps={ new(){ Name="Harvest Hollow", Scene="scenes/harvest.scene", Description="A lone farmhouse in the valley.", Icon="agriculture" } };
    public FarmMap[] Maps => Rules?.Maps?.Length>0 ? Rules.Maps : fallbackMaps;
    public int MapIndex => Math.Clamp(Save?.Map??0,0,Maps.Length-1);
    public FarmMap SelectedMap => Maps[MapIndex];
    static string SceneName(string path)
    {
        var name=(path??"").Replace('\\','/');
        name=name.Substring(name.LastIndexOf('/')+1);
        int dot=name.IndexOf('.');
        return dot<0?name:name.Substring(0,dot);
    }
    public bool OnSelectedMap => string.Equals(SceneName(SelectedMap.Scene),Scene.Name,StringComparison.OrdinalIgnoreCase);
    public void CycleMap(int step)
    {
        if(Phase!=Season.Menu || Save==null) return;
        Save.Map=((MapIndex+step)%Maps.Length+Maps.Length)%Maps.Length;
        Save.Store();
    }
    /// <summary>Menu entry point: loads the chosen map first if needed, then hosts.</summary>
    public bool Play(int privacy)
    {
        if(Phase!=Season.Menu) return false;
        if(!OnSelectedMap && !string.IsNullOrEmpty(SelectedMap.Scene))
        {
            PendingHost=privacy;
            if(Game.ChangeScene(SelectedMap.Scene)) return true;
            PendingHost=null;
        }
        Host(privacy);
        return false;
    }
    /// <summary>Host gives up the current run: goes straight to the defeat screen.</summary>
    public void Abandon()
    {
        if(!Networking.IsHost || !Active) return;
        Finish(false);
    }
    public IEnumerable<string> Issues()
    {
        foreach(var k in "House Field Boundary Generator Med Ammo Camera Spawn Ground Entry Hover Drop Plan Loot Trap Boss Pod Flak Wall Door Window".Split(' '))
        {
            int n=k is "Spawn" or "Ground" or "Entry" or "Hover" or "Drop" or "Plan" ? 8 : k=="Pod"?3:1;
            for(int i=0;i<n;i++) if(All(k).Count(x=>x.Index==i)!=1) yield return $"Missing or duplicate {k} {i}";
        }
        foreach(var x in Marks.Where(x=>x.Kind is "Window" or "Wall" or "Door" or "Field"))
            if(x.Size.x<=0 || x.Size.y<=0 || x.Size.z<=0) yield return $"Invalid dimensions on {x.GameObject.Name}";
    }
    [ConCmd("farm_markers")]
    public static void CheckMap()
    {
        var f=Game.ActiveScene.GetAllComponents<FarmMatch>().FirstOrDefault();
        if(f?.Marks==null) return;
        foreach(var issue in f.Issues()) Log.Warning(issue);
        Log.Info($"{f.Marks.Length} markers, {f.Issues().Count()} issues");
    }
    public void Host(int privacy)
    {
        if(!Networking.IsHost || Phase!=Season.Menu || Issues().Any()) return;
        solo=privacy<0;
        Difficulty=Math.Clamp(Save.Difficulty,0,Math.Min(Rules.Difficulties.Length-1,Save.Unlocked));
        Phase=Season.Lobby;
        if(!solo && !Networking.IsActive) Networking.CreateLobby(new LobbyConfig{MaxPlayers=8,Privacy=(LobbyPrivacy)privacy,Name=Rules.Title+" / "+Connection.Local.DisplayName,DestroyWhenHostLeaves=true});
    }
    void Join()
    {
        foreach(var c in Connection.All)
        {
            if((!c.IsActive && c!=Connection.Local) || (solo && c!=Connection.Local) || Team.Any(p=>p.Network.Owner==c) || Team.Count()>=8) continue;
            var slot=Enumerable.Range(0,8).First(i=>!Team.Any(p=>p.Seat==i));
            var obj=template.Clone(Pos("Spawn",slot),Rotation.Identity);
            obj.Name=c.DisplayName;
            var p=obj.Components.Get<Farmer>();
            p.Seat=slot;
            p.Dead=Fighting;
            if(Phase==Season.Planning) p.Balance=0;
            obj.NetworkSpawn(true,c);
        }
    }
    /// <summary>True when only the local player can be in this farm, so ready checks are pointless.</summary>
    public bool Solo => solo || (Networking.IsHost && Team.Count()<=1 && Connection.All.Count(c=>c.IsActive)<=1);
    /// <summary>Solo shortcut: ready the (only) farmer and move to the next phase in one click.</summary>
    public void Proceed()
    {
        if(!Networking.IsHost || !Solo || !Team.Any()) return;
        foreach(var p in Team) p.Ready=true;
        Advance();
    }
    public void SetDifficulty(int tier)
    {
        if(!Networking.IsHost || Phase!=Season.Lobby || tier<0 || tier>Math.Min(Rules.Difficulties.Length-1,Save.Unlocked)) return;
        Difficulty=tier;
        Save.Difficulty=tier; Save.Store();
        foreach(var x in Team) x.Ready=false;
    }
    public void Cancel()
    {
        if(!Networking.IsHost || Phase is not (Season.Lobby or Season.Planning))return;
        if(Phase==Season.Planning)
        {
            foreach(var p in Team){p.PlanId=-1;p.Ready=false;}
            Phase=Season.Lobby;
            return;
        }
        foreach(var p in Team.ToArray()) p.GameObject.Destroy();
        Phase=Season.Menu;
        if(Networking.IsActive)Networking.Disconnect();
    }
    public void Advance()
    {
        if(!Networking.IsHost || !Team.Any()) return;
        if(Phase is Season.Won or Season.Lost)
        {
            if(Team.Any(p=>!p.Ready)) return;
            Clear(false);
            Phase=Season.Lobby;
            foreach(var p in Team) { p.Ready=false; p.PlanId=-1; p.Restore(true); }
            return;
        }
        if(!Team.All(p=>p.Ready)) return;
        if(Phase==Season.Lobby) Phase=Season.Planning;
        else if(Phase==Season.Planning)
        {
            Run=Guid.NewGuid().ToString();
            Night=Coins=Ships=0;
            Wood=8; Scrap=6; Traps=2;
            FarmArt.Defenses(this);
            foreach(var p in Team)
            {
                if(p.PlanId>=0) Deploy(p.PlanId,Pos("Plan",p.PlanSlot));
                p.StartRun();
            }
            Dawn();
        }
        foreach(var p in Team) p.Ready=false;
    }
    public void Deploy(int id, Vector3 pos)
    {
        switch(id)
        {
            case 1: Wood+=12; break;
            case 2: Traps+=4; break;
            default: Spawn(new[]{"Harvester","","","Ammo","Med","Light","Decoy","Generator","Turret","Flak","Radio"}[id],pos,350); break;
        }
    }
    public FarmUnit Spawn(string kind,Vector3 position,int hp,int type=0,Vector3 size=default)
    {
        var g=new GameObject(true,kind);
        g.WorldPosition=position;
        var u=g.Components.Create<FarmUnit>();
        u.Kind=kind; u.Type=type; u.Hp=u.MaxHp=hp; u.Size=size;
        g.NetworkSpawn();
        return u;
    }
    [Rpc.Broadcast(NetFlags.HostOnly)]
    public void DirectorSound(Vector3 pos) => Sound.Play(Rules.Blast,pos);
    void Clear(bool temporary)
    {
        foreach(var u in Scene.GetAllComponents<FarmUnit>().ToArray())
            if(!temporary || u.Transient) u.GameObject.Destroy();
    }
    void Dawn()
    {
        Clear(true); Night++; Phase=Season.Prep;
        Clock=Endless && Night>1 && (Night-1)%5!=0?40:Rules.Prep[Math.Min(2,Night-1)];
        nightShips=Ships; Warning=EventName="";
        foreach(var p in Team) p.Restore(Night==1);
        int i=0;
        foreach(var x in All("Loot").OrderBy(_=>Game.Random.Float(0,1)).Take(Math.Min(24,14+Count-Difficulty)))
            Spawn("Loot",x.WorldPosition,1,i++<4?0:Game.Random.Int(0,6));
    }
    void Award()
    {
        float condition=Units.Where(u=>u.Kind=="Wall").Sum(u=>(float)u.Hp/u.MaxHp)/Math.Max(1,All("Wall").Count());
        Coins+=(int)MathF.Round(((Endless?40+Night*5:Rules.Rewards[Night-1])*(1+.1f*condition)+(Ships-nightShips)*Rules.ShipBonus)*Tier.Reward);
        foreach(var p in Team) p.Pay(Run,Night,Coins,false);
    }
    void Finish(bool win)
    {
        if(win) Coins+=(int)(Rules.Rewards[3]*Tier.Reward);
        Phase=win?Season.Won:Season.Lost;
        EventName=Warning="";
        foreach(var p in Team){ p.Ready=false; p.Pay(Run,Night,Coins,win); }
    }
    bool? showSiding;
    void UpdateScenery()
    {
        bool preview=Phase is Season.Menu or Season.Lobby or Season.Planning;
        if(showSiding==preview)return;
        showSiding=preview;
        foreach(var m in All("Wall"))
            foreach(var child in m.GameObject.Children) child.Enabled=preview;
    }
    protected override void OnUpdate()
    {
        if(Rules?.CanPlay()!=true)
        {
            Rules=FarmRules.Resolve(RulesPath);
            if(Phase==Season.Menu || Save==null) Save=FarmProfile.Load(Rules);
        }
        UpdateScenery();
        FarmArt.Sky(this);
        if(!Networking.IsHost || Phase==Season.Menu) return;
        if(Time.Now>=tick){tick=Time.Now+.45f;Join();}
        if(!Active || !Team.Any()) return;
        foreach(var p in Team.ToArray()) p.HostTick(this);
        if(!Team.Any(p=>p.Standing) && !Team.Any(p=>p.SelfAvailable && !p.Dead)){Finish(false);return;}
        Clock=Math.Max(0,Clock-Time.Delta);
        if(Phase==Season.Prep)
        {
            if(Clock>0 && Team.Count(p=>p.Ready)*2<=Team.Count()) return;
            Phase=Season.Night; Clock=Rules.Nights[Math.Min(Night-1,2)];
            foreach(var p in Team) p.Ready=false;
            Director.Begin();
        }
        Director.Tick();
        if(Phase==Season.Night && Clock<=0)
        {
            Award();
            if(Endless || Night<3){Dawn();return;}
            Phase=Season.Shields; EventName=""; Warning="";
            foreach(var x in All("Pod")) Spawn("Pod",x.WorldPosition,Director.Heavy(800));
            Spawn("Flak",Pos("Flak"),900);
        }
        else if(Phase==Season.Shields && !Units.Any(x=>x.Kind=="Pod"))
        {
            Phase=Season.Hull;
            Spawn("Hull",Pos("Boss"),Director.Heavy(Rules.BossHealth));
        }
        else if(Phase==Season.Hull && !Units.Any(x=>x.Kind=="Hull"))
        {
            Phase=Season.Core;
            Spawn("Core",Pos("Boss"),Director.Heavy(Rules.BossHealth/2));
        }
        else if(Phase==Season.Core && !Units.Any(x=>x.Kind=="Core")) Finish(true);
    }
}
