using Sandbox;
using Sandbox.Network;
using System;
using System.Linq;
using System.Collections.Generic;

public sealed class SlopMission : Component
{
    [Property] public GameObject Template { get; set; }
    [Property] public int WaveSize { get; set; } = 8;
    [Sync(SyncFlags.FromHost)] public int Seed { get; set; }
    [Sync(SyncFlags.FromHost)] public int Phase { get; set; }
    public const int Width = 9, Step = 256;
    public static Vector3 Point(int i) => new Vector3(i % Width, i / Width, 0) * Step;
    public static int Cell(Vector3 p) => Math.Clamp((int)MathF.Round(p.x / Step),0,8) + Width * Math.Clamp((int)MathF.Round(p.y / Step),0,8);
    public IEnumerable<SlopOperator> Team => Scene.GetAllComponents<SlopOperator>().Where(x=>x.Active);
    readonly HashSet<int> walls = new();
    readonly List<GameObject> terrain = new();
    int built;
    float restart;
    protected override void OnStart()
    {
        if (!Networking.IsHost) return;
        Seed = Game.Random.Int(1,999999);
        if (!Networking.IsActive) Networking.CreateLobby(new LobbyConfig { MaxPlayers=6, Privacy=LobbyPrivacy.FriendsOnly, Name="Versus Slop", DestroyWhenHostLeaves=true });
    }

    void Block(Vector3 at, Vector3 size, Color tint, bool solid=true)
    {
        var g = new GameObject(true,solid ? "Fortification" : "Signal");
        g.NetworkMode = NetworkMode.Never;
        terrain.Add(g);
        g.WorldPosition = at;
        g.WorldScale = size / 50f;
        var model = g.Components.Create<ModelRenderer>();
        model.Model = Model.Load("models/dev/box.vmdl");
        model.Tint = tint;
        if (solid) g.Components.Create<BoxCollider>().Scale = Vector3.One * 50;
    }

    void Build()
    {
        foreach(var g in terrain) g.Destroy();
        terrain.Clear();
        walls.Clear();
        built = Seed;
        var rng = new Random(Seed);
        Color concrete = new(0.35f,0.39f,0.42f);
        Block(new(1024,1024,-20),new(2400,2400,40),new Color(.19f,.22f,.21f));
        foreach(int edge in new[]{-144,2192})
        {
            Block(new(edge,1024,96),new(32,2400,192),concrete);
            Block(new(1024,edge,96),new(2400,32,192),concrete);
        }
        // Open even-numbered avenues guarantee a route through every district.
        for(int i=0;i<81;i++)
        {
            int x=i%9,y=i/9;
            if(x%2==0 || y%2==0 || rng.Next(5)==0) continue;
            walls.Add(i);
            int h = rng.Next(2,6)*64;
            Block(Point(i)+Vector3.Up*h/2,new(248,248,h),rng.Next(2)==0?concrete:new Color(.37f,.24f,.17f));
        }
        Block(new(0,0,1),new(240,240,2),Color.Green,false);
        Block(Point(80)+Vector3.Up*96,new(32,32,192),Color.Yellow,false);
        if(Networking.IsHost) Wave();
    }

    public Vector3 Waypoint(Vector3 from,Vector3 goal)
    {
        int start=Cell(from), end=Cell(goal);
        if(start==end) return goal;
        var queue=new Queue<int>();
        var seen=new HashSet<int>{end};
        queue.Enqueue(end);
        while(queue.Count>0)
        {
            int p=queue.Dequeue();
            foreach(int n in new[]{p+1,p-1,p+9,p-9})
            {
                if(n<0 || n>=81 || Math.Abs(n%9-p%9)>1 || walls.Contains(n) || !seen.Add(n)) continue;
                if(n==start) return Point(p);
                queue.Enqueue(n);
            }
        }
        return from;
    }

    void Wave()
    {
        for(int i=0;i<WaveSize+Phase*3;i++)
        {
            int cell;
            do cell=Game.Random.Int(0,80);
            while(walls.Contains(cell) || Point(cell).Distance(Point(Phase==0?0:80))<800);
            var g=new GameObject(true,"Infected");
            g.WorldPosition=Point(cell)+Vector3.Up*2;
            var body=g.Components.Create<SkinnedModelRenderer>();
            body.Model=Model.Load("models/player/sbzombie/zombie_male.vmdl");
            body.Tint=new Color(.85f,.42f,.32f);
            var hit=g.Components.Create<BoxCollider>();
            hit.Center=Vector3.Up*34;
            hit.Scale=new(32,32,68);
            hit.IsTrigger=true;
            g.Components.Create<SlopInfected>();
            g.NetworkSpawn();
        }
    }

    public void Activate(SlopOperator user)
    {
        if(Phase!=0 || user.WorldPosition.Distance(Point(80))>140) return;
        Phase=1;
        foreach(var p in Team) p.Checkpoint();
        Wave();
    }

    protected override void OnUpdate()
    {
        if(Seed==0) return;
        if(built!=Seed) Build();
        if(!Networking.IsHost) return;
        foreach(var c in Connection.All)
        {
            if(!c.IsActive || Team.Any(p=>p.Network.Owner==c)) continue;
            int slot=Team.Count();
            var g=Template.Clone(new Vector3(slot%3*52-52,slot/3*52,8),Rotation.Identity);
            g.Name=c.DisplayName;
            g.NetworkSpawn(true,c);
        }
        foreach(var p in Team)
            if(p.WorldPosition.z < -100) p.Hurt(1000);
        if(Phase>=2)
        {
            if(Time.Now<restart) return;
            foreach(var z in Scene.GetAllComponents<SlopInfected>().ToArray()) z.GameObject.Destroy();
            foreach(var p in Team.ToArray()) p.GameObject.Destroy();
            Phase=0;
            Seed=Seed%999999+1;
            return;
        }
        if(!Team.Any()) return;
        var up=Team.Where(p=>p.Health>0).ToArray();
        if(up.Length==0) Phase=3;
        else if(Phase==1 && up.All(p=>p.WorldPosition.Distance(Vector3.Zero)<155)) Phase=2;
        if(Phase>=2) restart=Time.Now+8;
    }
}

public sealed class SlopInfected : Component
{
    public int Health=90;
    float think,attack;
    Vector3 next;
    SlopMission mission;
    protected override void OnStart() => mission=Scene.GetAllComponents<SlopMission>().First();
    protected override void OnFixedUpdate()
    {
        if(!Networking.IsHost || mission.Phase>=2 || Health<=0) return;
        if(Time.Now>=think)
        {
            think=Time.Now+.23f;
            var target=mission.Team.Where(p=>p.Health>0).OrderBy(p=>p.WorldPosition.Distance(WorldPosition)).FirstOrDefault();
            if(target==null) return;
            var delta=target.WorldPosition-WorldPosition;
            if(delta.Length<60 && Time.Now>attack)
            {
                target.Hurt(14);
                attack=Time.Now+1.1f;
            }
            next=delta.WithZ(0).Length<44 ? WorldPosition : mission.Waypoint(WorldPosition,target.WorldPosition);
        }
        var dir=(next-WorldPosition).WithZ(0);
        var renderer=Components.Get<SkinnedModelRenderer>();
        renderer.Animation.Parameters.TrySet("move_speed",dir.Length<8?0f:87f);
        renderer.Animation.Parameters.TrySet("move_x",dir.Length<8?0f:87f);
        if(dir.Length<8) return;
        WorldRotation=Rotation.LookAt(dir.Normal);
        WorldPosition+=dir.Normal*Time.Delta*87;
    }
}