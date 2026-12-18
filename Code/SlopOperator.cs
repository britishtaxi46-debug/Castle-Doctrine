using Sandbox;
using System;
using System.Linq;

public sealed class SlopOperator : Component
{
    [Sync(SyncFlags.FromHost)] public int Health { get; set; } = 100;
    [Sync(SyncFlags.FromHost)] public int Armor { get; set; } = 40;
    [Sync(SyncFlags.FromHost)] public int Ammo { get; set; } = 30;
    [Sync(SyncFlags.FromHost)] public int Reserve { get; set; } = 150;
    [Sync(SyncFlags.FromHost)] public int Role { get; set; }
    [Sync(SyncFlags.FromHost)] public bool Reloading { get; set; }
    float shot, reload, bleed, input, kick, hit;
    SlopMission mission;
    PlayerController pc;
    GameObject gun;
    int xp, credits;
    bool rewarded;
    protected override void OnStart()
    {
        pc=Components.Get<PlayerController>();
        mission=Scene.GetAllComponents<SlopMission>().First();
        if(IsProxy) return;
        gun=new GameObject(true,"Service rifle");
        gun.NetworkMode=NetworkMode.Never;
        gun.Components.Create<ModelRenderer>().Model=Model.Load("weapons/m4a1/w_m4a1.vmdl");
        xp=FileSystem.Data.ReadJson<int>("versus-xp.json",0);
        credits=FileSystem.Data.ReadJson<int>("versus-credits.json",0);
    }
    protected override void OnDestroy()
    {
        if(gun.IsValid()) gun.Destroy();
    }
    public void Hurt(int damage)
    {
        if(!Networking.IsHost || Health<=0) return;
        int absorb=Math.Min(Armor,damage);
        Armor-=absorb;
        Health=Math.Max(0,Health-damage+absorb);
        if(Health==0) bleed=Time.Now+25;
    }
    public void Checkpoint()
    {
        Reserve=150;
        Armor=Role==1?80:40;
        if(Health<=0) Relocate(SlopMission.Point(80)+new Vector3(-60,0,8));
        Health=100;
    }
    [Rpc.Owner(NetFlags.HostOnly)]
    void Relocate(Vector3 pos) => WorldPosition=pos;

    [Rpc.Host(NetFlags.OwnerOnly)]
    void ActionRequest(int action)
    {
        if(Health<=0 || mission.Phase>=2) return;
        if(action==1 && !Reloading && Ammo<30 && Reserve>0)
        {
            Reloading=true;
            reload=Time.Now+1.65f;
        }
        if(action==2)
        {
            var friend=mission.Team.FirstOrDefault(p=>p.Health==0 && p.WorldPosition.Distance(WorldPosition)<110);
            if(friend!=null) friend.Health=Role==0?90:50;
            else mission.Activate(this);
        }
        if(action==4 && mission.Phase==0 && WorldPosition.Length<150 && Armor==40 && Health==100 && Role==0)
        {
            Role=1;
            Armor=80;
        }
    }

    [Rpc.Host(NetFlags.OwnerOnly)]
    void Shoot(Vector3 direction)
    {
        if(Health<=0 || mission.Phase>=2 || Reloading || Ammo<=0 || Time.Now<shot || !(direction.Length>.99f && direction.Length<1.01f)) return;
        if(!(Vector3.Dot(pc.EyeAngles.Forward,direction)>.6f)) return;
        shot=Time.Now+.095f;
        Ammo--;
        var eye=pc.EyePosition;
        var tr=Scene.Trace.Ray(eye,eye+direction*5000).IgnoreGameObjectHierarchy(GameObject).HitTriggers().Run();
        var z=tr.GameObject?.Components.Get<SlopInfected>();
        if(z.IsValid() && (z.Health-=tr.EndPosition.z-z.WorldPosition.z>53?95:34)<=0) z.GameObject.Destroy();
        Feedback(z!=null);
    }
    [Rpc.Broadcast(NetFlags.HostOnly)]
    void Feedback(bool landed)
    {
        Sound.Play("weapons/m4a1/sounds/m4a1_shoot.sound",WorldPosition);
        if(IsProxy) return;
        if(landed) hit=Time.Now+.16f;
        kick=1;
        pc.EyeAngles+=new Angles(-.55f,Game.Random.Float(-.18f,.18f),0);
    }

    protected override void OnUpdate()
    {
        if(Networking.IsHost)
        {
            if(Health==0 && Time.Now>bleed) Health=-1;
            if(Reloading && Time.Now>=reload)
            {
                int n=Math.Min(30-Ammo,Reserve);
                Ammo+=n;
                Reserve-=n;
                Reloading=false;
            }
        }
        if(IsProxy || !Scene.Camera.IsValid()) return;
        if(WorldPosition.z < -100)
        {
            pc.Body.Velocity=Vector3.Zero;
            WorldPosition=new Vector3(0,0,10);
        }
        bool alive=Health>0 && mission.Phase<2;
        pc.UseInputControls=alive;
        if(!alive) pc.WishVelocity=Vector3.Zero;
        if(alive)
        {
            if(Input.Pressed("Reload")) ActionRequest(1);
            if(Input.Pressed("Use")) ActionRequest(2);
            if(Input.Pressed("Slot2")) ActionRequest(4);
            if(Input.Down("Attack1") && Time.Now>=input && !Reloading && Ammo>0)
            {
                input=Time.Now+.109f;
                Shoot((pc.EyeAngles.Forward+Vector3.Random*(Input.Down("Attack2")?.002f:.012f)).Normal);
            }
        }
        if(mission.Phase==2 && !rewarded)
        {
            rewarded=true;
            FileSystem.Data.WriteJson("versus-xp.json",xp+=250);
            FileSystem.Data.WriteJson("versus-credits.json",credits+=100);
        }
        Hud();
    }

    protected override void OnPreRender()
    {
        if(IsProxy || !gun.IsValid() || !Scene.Camera.IsValid()) return;
        var cam=Scene.Camera;
        if(Health<0 && mission.Team.FirstOrDefault(p=>p.Health>0) is {} ally)
        {
            var view=ally.Components.Get<PlayerController>();
            cam.WorldPosition=view.EyePosition;
            cam.WorldRotation=view.EyeAngles.ToRotation();
        }
        gun.Enabled=Health>0 && !pc.ThirdPerson;
        if(!gun.Enabled) return;
        kick=Math.Max(0,kick-Time.Delta*7);
        bool aim=Input.Down("Attack2");
        var rot=cam.WorldRotation;
        cam.FieldOfView=aim?65:90;
        gun.WorldPosition=cam.WorldPosition+rot*new Vector3(19-kick*2,aim?0:-7,Reloading?-18:aim?-11:-13);
        gun.WorldRotation=rot*Rotation.FromPitch(-kick*3);
    }

    void Hud()
    {
        
        var mid=Screen.Size/2;
        void Label(string s,float y,Color color,float size=20) {
            using var hud=Scene.Camera.BeginHud();
            hud.TextStyle=TextStyle.Default.WithSize(size).WithColor(color).WithAlignment(TextFlag.Center);
            hud.Text(s,new Rect(0,y-18,Screen.Width,36));
        }
        var dest=mission.Phase==0?SlopMission.Point(80):Vector3.Zero;
        string order=mission.Phase switch {
            0=>"ACTIVATE YELLOW RELAY  [E]",
            1=>"REGROUP ON GREEN PAD",
            2=>"EXTRACTED    +250 XP    +100 CR    /    REDEPLOYING",
            _=>"SQUAD LOST    /    REDEPLOYING" };
        if(mission.Phase<2)
        {
            var delta=dest-WorldPosition;
            float bearing=Angles.NormalizeAngle(delta.EulerAngles.yaw-pc.EyeAngles.yaw);
            order+=$"    {(int)(delta.Length*.0254f)} m    "+(Math.Abs(bearing)<12?"AHEAD":bearing>0?"< LEFT":"RIGHT >");
        }
        Label(order,48,Color.Yellow,24);
        Label($"VERSUS SLOP    /    SECTOR {mission.Seed}    /    {xp} XP    {credits} CR",80,Color.White,16);
        Label(Health<0?"SPECTATING":Health==0?"DOWNED    /    NEED REVIVE":Time.Now<hit?"X":"+",mid.y,Time.Now<hit?Color.Red:Color.White,26);
        Label($"{(Role==0?"DOC":"BULWARK")}    {Math.Max(0,Health)} HP    {Armor} ARMOR         M4    {(Reloading?"RELOADING":$"{Ammo} / {Reserve}")}",Screen.Height-60,Color.White,24);
        int row=0;
        foreach(var mate in mission.Team.Where(p=>p!=this))
        {
            string status=mate.Health<0?"OUT":mate.Health==0?"DOWN":$"{mate.Health} HP";
            Label($"{mate.GameObject.Name}    {status}    {(int)(mate.WorldPosition.Distance(WorldPosition)*.0254f)} m",110+row++*21,mate.Health>0?Color.White:Color.Red,16);
        }
        if(mission.Team.Any(p=>p!=this && p.Health==0 && p.WorldPosition.Distance(WorldPosition)<110))
            Label("[E] REVIVE",mid.y+60,Color.Green);
        else if(WorldPosition.Length<150 && mission.Phase==0 && Role==0)
            Label("DOC  /  stronger revives      [2] switch to BULWARK  /  extra armor",Screen.Height-104,Color.White,17);
    }
}