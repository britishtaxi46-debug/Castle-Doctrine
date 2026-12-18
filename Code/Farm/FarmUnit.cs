using System;
using Sandbox.Network;
using static FarmArt;

public sealed partial class FarmUnit : Component
{
    [Sync(SyncFlags.FromHost)] public string Kind { get; set; } = "";
    [Sync(SyncFlags.FromHost)] public int Type { get; set; }
    [Sync(SyncFlags.FromHost)] public int Hp { get; set; }
    [Sync(SyncFlags.FromHost)] public int MaxHp { get; set; }
    [Sync(SyncFlags.FromHost)] public Vector3 Size { get; set; }
    [Sync(SyncFlags.FromHost)] public int Boards { get; set; }
    [Sync(SyncFlags.FromHost)] public float Boost { get; set; }
    [Sync(SyncFlags.FromHost)] public int Fuel { get; set; } = 80;
    [Sync(SyncFlags.FromHost)] public bool Running { get; set; }
    [Sync(SyncFlags.FromHost)] public int LeftEngine { get; set; }
    [Sync(SyncFlags.FromHost)] public int RightEngine { get; set; }
    public bool Hostile => Kind is "Alien" or "Ship" or "Pod" or "Core" or "Hull";
    public bool Transient => Hostile || Kind is "Loot" or "Bolt" or "Cloud" or "Dynamite" or "Acid" or "Strike" or "Wreck" or "Twister";
    public bool Interactive => Kind is "Window" or "Door" or "Wall" or "Generator" or "Flak" or "Turret" or "Med" or "Ammo" or "Harvester" or "Loot" or "Trap";
    public string Label => Hp<=0?"Repair "+Kind:Kind=="Loot"?new[]{"Planks","Scrap","Ammo","Bandages","Dynamite","Trap","Fuel"}[Type]:
        Kind=="Alien"?f.Rules.Aliens[Type].Name:Kind is "Door" or "Window"?$"{Kind}  {Boards}/4":Kind=="Harvester"?$"Harvester {(Running?"ON":"OFF")}  {Fuel}":Kind;
    FarmMatch f;
    float next,attack;
    int visual=-1;
    GameObject art;
    BoxCollider box;
    protected override void OnStart()
    {
        f=Scene.GetAllComponents<FarmMatch>().First();
        if(Networking.IsHost && Kind=="Ship") LeftEngine=RightEngine=f.Director.Heavy(f.Rules.EngineHealth);
        if(Kind=="Ship") Sound.Play(f.Rules.Beam,WorldPosition);
    }
    void Paint()
    {
        if(art.IsValid()) art.Destroy();
        art=new GameObject(true,Kind+" details");art.NetworkMode=NetworkMode.Never;art.Parent=GameObject;art.LocalPosition=Vector3.Zero;art.LocalRotation=Rotation.Identity;
        GameObject Part(Vector3 p,Vector3 s,Color c,bool ball=false)=>Shape(f,art,p,s,c,ball);
        Vector3 bounds=Size,center=Vector3.Zero;
        bool solid=false;
        switch(Kind)
        {
            case "Window":case "Door":
                for(int i=0;i<Boards;i++)
                {
                    var p=new Vector3(0,0,-Size.z*.5f+(i+.5f)*Size.z/4);
                    var plank=Part(p,Size.WithZ(Size.z*.19f),i%2==0?Oak:Cream);
                    plank.Components.Create<BoxCollider>().Scale=Vector3.One*50;
                }
                return;
            case "Wall":
                solid=true;
                Part(center,Size,Hp<MaxHp*.5f?Oak:Red);
                for(int j=-2;j<=2;j++) Part(new(0,0,j*22),Size.WithZ(2)+new Vector3(2,2,0),Oak);
                break;
            case "Alien":
                float scale=Type==9?2.1f:Type==0?.62f:1;
                float width=Type==7?62:Type==6?51:34;
                bounds=new Vector3(width,35,70)*scale;center=Vector3.Up*35*scale;
                var skin=Type==8?Dark:Type==6?Red:Violet;
                Part(center,new Vector3(width,34,44)*scale,skin,true);
                Part(new Vector3(5,0,58)*scale,new Vector3(30,38,28)*scale,Dark,true);
                Part(new Vector3(18,0,59)*scale,new Vector3(5,29,6)*scale,Glow);
                foreach(int i in new[]{-1,1})
                {
                    Part(new Vector3(0,i*11,12)*scale,new Vector3(12,9,24)*scale,Dark);
                    Part(new Vector3(Type==1?14:3,i*19,36)*scale,new Vector3(Type==1?36:11,10,Type==4?45:20)*scale,skin);
                    Part(new Vector3(-3,i*13,71)*scale,new Vector3(5,6,7+Type*2)*scale,Glow);
                }
                if(Type==7) Part(new(20,0,37),new(4,70,53),new Color(.14f,.66f,.78f));
                if(Type==9) Part(new(-35,0,78),new(9,43,38),Gold);
                break;
            case "Ship":case "Wreck":case "Hull":case "Core":
                float k=Kind=="Hull"?3.6f:Kind=="Core"?2:1;
                bounds=new Vector3(252,364,91)*k;
                Part(center,new Vector3(260,240,98)*k,Dark,true);
                Part(center,new Vector3(267,245,17)*k,Kind=="Core"?Gold:Glow,true);
                Part(new Vector3(0,0,36)*k,new Vector3(126,127,53)*k,Violet,true);
                foreach(int i in new[]{-1,1})
                {
                    Part(new Vector3(0,145*i,0)*k,new Vector3(179,86,60)*k,Dark);
                    Part(new Vector3(0,145*i,-29)*k,new Vector3(149,83,21)*k,Kind=="Ship" && (i<0?LeftEngine:RightEngine)<=0?Red:Gold);
                }
                break;
            case "Bolt":Part(center,new(12,12,12),Glow,true);return;
            case "Strike":case "Cloud":case "Acid":case "Twister":case "Dynamite":
                var tint=Kind=="Cloud"?Glow:Kind=="Acid"?Violet:Gold;
                for(int i=0;i<12;i++)
                {
                    var a=i*MathF.PI/6;
                    Part(new(MathF.Cos(a)*142,MathF.Sin(a)*142,4),new(26,26,6),tint);
                }
                Part(Vector3.Up*14,new(19,19,26),tint,true);
                if(Kind=="Twister") for(int i=1;i<=6;i++) Part(Vector3.Up*i*54,new(i*49,i*49,65),Dark,true);
                return;
            case "Trap": Part(Vector3.Up*3,new(48,48,5),Red);Part(Vector3.Up*7,new(32,32,5),Gold);return;
            case "Loot":
                Part(Vector3.Up*12,new(29,25,24),Oak);Part(Vector3.Up*24,new(31,27,5),Gold);
                Part(Vector3.Up*37,new(7,7,9),Cream,true);return;
            default:
                bounds=Kind=="Pod"?new(84,84,132):Kind=="Harvester"?new(98,124,70):new(48,46,54);
                center=Vector3.Up*bounds.z*.5f;
                solid=true;
                Color color=Kind switch{"Pod"=>Violet,"Med"=>Red,"Generator"=>Gold,"Ammo"=>new Color(.16f,.42f,.21f),_=>Oak};
                Part(center,bounds,color);
                Part(center*1.95f,bounds.WithZ(7),Kind=="Pod"?Glow:Hp<=0?Red:Cream);
                if(Kind=="Med"){Part(center+Vector3.Up*32,new(26,7,4),Cream);Part(center+Vector3.Up*32,new(7,26,4),Cream);}
                if(Kind is "Turret" or "Flak") Part(new(18,0,66),new(76,12,15),Dark);
                if(Kind=="Harvester") for(int j=-3;j<=3;j++) Part(new(62,j*17,13),new(47,9,22),Running?Gold:Dark);
                if(Kind=="Light")
                {
                    var lamp=Part(Vector3.Up*88,new(31,31,34),new Color(4,3,1),true);
                    var bulb=lamp.Components.Create<PointLight>();
                    bulb.Radius=690;bulb.LightColor=new Color(1,.74f,.34f)*3;
                }
                break;
        }
        box??=Components.Create<BoxCollider>();
        box.Scale=bounds;box.Center=center;box.IsTrigger=!solid;box.Enabled=Hp>0;
    }
    public void Damage(int amount,Farmer source=null,Vector3? impact=null)
    {
        if(!Networking.IsHost || Hp<=0 || amount<=0) return;
        if(Kind is "Window" or "Door")
        {
            if(Boards==0) return;
            Hp-=amount;if(Hp<=0){Boards--;Hp=f.Rules.BoardHealth;}return;
        }
        if(Kind=="Ship" && impact.HasValue)
        {
            float y=impact.Value.y-WorldPosition.y;
            if(Math.Abs(y)>103)
            {
                if(y<0) LeftEngine=Math.Max(0,LeftEngine-amount);else RightEngine=Math.Max(0,RightEngine-amount);
                if(LeftEngine+RightEngine>0) return;
                amount=Hp;
            }
            else amount=(int)(amount*.35f);
        }
        if(Kind=="Alien" && source!=null)
        {
            if(Type==9 && Vector3.Dot(WorldRotation.Forward,(source.WorldPosition-WorldPosition).Normal)<-.4f) amount*=2;
            if(Type!=7 && source.WorldPosition.Distance(WorldPosition)>160 && f.Units.Any(x=>x.Kind=="Alien" && x.Type==7 && x.WorldPosition.Distance(WorldPosition)<140)) amount/=3;
        }
        Hp=Math.Max(0,Hp-amount);
        if(Hp>0) return;
        if(Kind is "Wall" or "Generator" or "Med" or "Ammo" or "Turret" or "Harvester" or "Flak") return;
        if(Kind=="Ship"){f.Ships++;f.Spawn("Wreck",WorldPosition,1);}
        if(Kind=="Alien" && source!=null) source.Kills++;
        if(Kind=="Alien" && Type==6) Explode(f,WorldPosition,145,85,source);
        GameObject.Destroy();
    }
    public static void Explode(FarmMatch game,Vector3 point,float radius,int damage,Farmer source=null)
    {
        foreach(var p in game.Team.Where(x=>x.WorldPosition.Distance(point)<radius)) p.Hurt(damage,source?.NameTag??"Blast");
        foreach(var u in game.Units.Where(x=>x.WorldPosition.Distance(point)<radius && (x.Hostile || x.Interactive && x.Kind!="Loot")).ToArray())
            if(u.IsValid()) u.Damage(damage,source);
        game.DirectorSound(point);
    }
    public void Use(Farmer p)
    {
        if(!Networking.IsHost || p.WorldPosition.Distance(WorldPosition+Vector3.Down*36)>112 || !p.Standing) return;
        if(Hp<=0){Repair(p);return;}
        switch(Kind)
        {
            case "Loot":
                switch(Type)
                {
                    case 0:f.Wood+=4;break;
                    case 1:f.Scrap+=4;break;
                    case 2:p.Refill(false);break;
                    case 3:p.Hp=Math.Min(100,p.Hp+40);break;
                    case 4:p.Grenades+=2;break;
                    case 5:f.Traps++;break;
                    case 6:foreach(var u in f.Units.Where(u=>u.Kind=="Harvester"))u.Fuel+=40;break;
                }
                Hp=0;GameObject.Destroy();break;
            case "Window":case "Door":
                if(Boards<4 && f.Wood>0){Boards++;f.Wood--;Hp=f.Rules.BoardHealth+(p.Job==4?p.B*20:0);}break;
            case "Med": if(p.Hp<100 && Time.Now>next){p.Hp=Math.Min(100,p.Hp+35);next=Time.Now+8;}break;
            case "Ammo":p.Refill(false);break;
            case "Harvester":Running=!Running;break;
            case "Trap":f.Traps++;GameObject.Destroy();break;
            case "Flak":
                var tr=Scene.Trace.Ray(p.Pc.EyePosition,p.Pc.EyePosition+p.Pc.EyeAngles.Forward*6500).IgnoreGameObjectHierarchy(p.GameObject).IgnoreGameObjectHierarchy(GameObject).HitTriggers().Run();
                tr.GameObject?.Components.GetInAncestorsOrSelf<FarmUnit>()?.Damage(400,p);
                tr.GameObject?.Components.GetInAncestorsOrSelf<Farmer>()?.Hurt(400,p.NameTag);
                f.DirectorSound(WorldPosition);break;
            case "Generator":if(f.EventName=="Blackout")f.EventName="";else Repair(p);break;
            case "Turret":if(Fuel<80){Fuel=80;break;} Repair(p);break;
            default:Repair(p);break;
        }
    }
    void Repair(Farmer p)
    {
        if(f.Scrap<=0 || Hp>=MaxHp) return;
        f.Scrap--;Hp=Math.Min(MaxHp,Hp+145+(p.Job==0?Cure(p):0));
    }
    static int Cure(Farmer p)=>60+p.C*20;
    protected override void OnUpdate()
    {
        if(!f.IsValid() || f.Rules==null || string.IsNullOrEmpty(Kind)) return;
        int state=Boards+(Hp<=0?10:Hp*2<MaxHp?20:0)+(Running?40:0)+(LeftEngine>0?80:0)+(RightEngine>0?160:0);
        if(state!=visual)
        {
            visual=state;
            if(Hp<=0){if(art.IsValid()) art.Destroy();
                art=Shape(f,GameObject,Vector3.Zero,new(22,22,6),Gold);
                if(box.IsValid()) box.Enabled=false;}
            else Paint();
        }
        if(Kind=="Light" && art.IsValid()) art.Enabled=f.Powered;
        if(!Networking.IsHost || !f.Active || Hp<=0) return;
        age+=Time.Delta;
        if(Boost>0) Boost=Math.Max(0,Boost-Time.Delta);
        if(Kind=="Alien"){Think();return;}
        if(Kind is "Ship" or "Wreck" or "Hull" or "Core"){Fly();return;}
        if(Kind=="Bolt"){Bolt();return;}
        if(Time.Now<next) return;
        next=Time.Now+.2f;
        switch(Kind)
        {
            case "Trap":
                if(age>1 && (f.Units.Any(x=>x.Kind=="Alien" && Near(x,55)) || f.Team.Any(x=>Near(x,42))))
                {Hp=0;Explode(f,WorldPosition,92,f.Rules.TrapDamage);GameObject.Destroy();}break;
            case "Turret":
                if(!f.Powered || Fuel<=0 || Time.Now<attack) break;
                var target=f.Units.Where(u=>u.Kind=="Alien" && Near(u,780)).OrderBy(u=>u.WorldPosition.Distance(WorldPosition)).FirstOrDefault();
                if(target==null) break;
                var tr=Scene.Trace.Ray(WorldPosition+Vector3.Up*65,target.WorldPosition+Vector3.Up*28).IgnoreGameObjectHierarchy(GameObject).HitTriggers().Run();
                var hit=tr.GameObject?.Components.GetInAncestorsOrSelf<FarmUnit>();
                if(hit?.Kind=="Alien"){hit.Damage(Boost>0?65:32);Fuel--;attack=Time.Now+(Boost>0?.15f:.42f);}
                break;
            case "Harvester":
                if(!Running || Fuel<=0) break;
                next=Time.Now+.48f;Fuel--;
                foreach(var u in f.Units.Where(x=>x.Kind=="Alien" && Near(x,140)).ToArray()) u.Damage(Boost>0?400:160);
                foreach(var p in f.Team.Where(p=>Near(p,115))) p.Hurt(70,"Harvester");
                break;
            case "Cloud":case "Acid":
                next=Time.Now+1;
                foreach(var p in f.Team.Where(x=>x.Standing && Near(x,145)))
                    if(Kind=="Cloud") p.Hp=Math.Min(100,p.Hp+Type);else p.Hurt(9,"Acid");
                if(age>7)GameObject.Destroy();break;
            case "Dynamite":case "Strike":
                if(age>2){Explode(f,WorldPosition,160,Type);GameObject.Destroy();}break;
            case "Twister":
                WorldPosition+=Vector3.Forward*35;
                foreach(var p in f.Team.Where(x=>Near(x,115)))p.Hurt(6,"Twister");
                foreach(var u in f.Units.Where(x=>Near(x,115) && x!=this && (x.Hostile || x.Kind=="Wall")).ToArray())u.Damage(44);
                if(age>22)GameObject.Destroy();break;
        }
    }
    float age;
    bool Near(Component x,float range)=>x.WorldPosition.Distance(WorldPosition)<range;
}
