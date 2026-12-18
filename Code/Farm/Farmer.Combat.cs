using System;
using Sandbox.Network;
using static FarmArt;

public sealed partial class Farmer
{
    [Sync(SyncFlags.FromHost)] public int Slot { get; set; }
    [Sync(SyncFlags.FromHost)] public int Ammo { get; set; }
    [Sync(SyncFlags.FromHost)] public int Reserve { get; set; }
    [Sync(SyncFlags.FromHost)] public float Reloading { get; set; }
    [Sync(SyncFlags.FromHost)] public int Hits { get; set; }
    [Sync(SyncFlags.FromHost)] public float Tracking { get; set; }
    public int Weapon => Slot==0?Primary:Slot==1?Side:Melee;
    public Gun Spec => Farm.Rules.Guns[Weapon];
    public int Capacity => Spec.Mag+(Slot==0 && Upgrades>=2?Math.Max(1,Spec.Mag/5):0);
    readonly int[] clip=new int[3],stock=new int[3];
    float nextShot,predicted,flash,hitTime,bobPhase;
    int shown=-1,previous;
    GameObject gun,muzzle;
    public bool Hit => Time.Now<hitTime;
    public bool Friendly;
    public void Refill(bool full)
    {
        if(full) Slot=0;
        for(int i=0;i<3;i++)
        {
            var g=Farm.Rules.Guns[i==0?Primary:i==1?Side:Melee];
            if(full) clip[i]=g.Mag;
            stock[i]=g.Mag*6;
        }
        Ammo=clip[Slot];Reserve=stock[Slot];Reloading=0;
    }
    void ReloadTick()
    {
        Tracking=Math.Max(0,Tracking-Time.Delta);
        if(Reloading<=0) return;
        Reloading=Math.Max(0,Reloading-Time.Delta);
        if(Reloading>0) return;
        int n=Math.Min(Reserve,Capacity-Ammo);
        Ammo=clip[Slot]+=n; Reserve=stock[Slot]-=n;
    }
    [Rpc.Host(NetFlags.OwnerOnly)]
    void Switch(int index)
    {
        if(!Farm.Active || !Standing || index<0 || index>3) return;
        if(index==3)
        {
            if(Reloading==0 && Ammo<Capacity && Reserve>0) Reloading=Spec.Reload;
            return;
        }
        Slot=index;Ammo=clip[index];Reserve=stock[index];Reloading=0;
        nextShot=Math.Max(nextShot,Time.Now+.18f);
    }
    void CombatInput()
    {
        if(Input.Pressed("Slot1")) Switch(0);
        if(Input.Pressed("Slot2")) Switch(1);
        if(Input.Pressed("Slot3")) Switch(2);
        if(Input.Pressed("Reload")) Switch(3);
        if(Input.Pressed("Drop")) Action(0);
        if(Input.Pressed("Slot4")) Action(1);
        if(Input.Pressed("Slot5")) Action(2);
        var cam=Scene.Camera;
        if(!cam.IsValid()) return;
        var ray=Scene.Trace.Ray(cam.WorldPosition,cam.WorldPosition+cam.WorldRotation.Forward*6500).IgnoreGameObjectHierarchy(GameObject).HitTriggers().Run();
        Friendly=ray.GameObject?.Components.GetInAncestorsOrSelf<Farmer>()!=null;
        if(Input.Down("Attack1") && Time.Now>=predicted && Reloading<=0 && Ammo>0)
        {
            predicted=Time.Now+Spec.Delay;
            var aim=(ray.EndPosition-Pc.EyePosition).Normal;
            Fire(aim,Input.Down("Attack2"));
            Pc.EyeAngles+=new Angles(-Spec.Kick*(Slot==0 && Upgrades>=4?.8f:1),Game.Random.Float(-.18f,.18f),0);
            flash=Time.Now+.065f;
        }
        if(Hits!=previous){previous=Hits;hitTime=Time.Now+.14f;}
    }
    [Rpc.Host(NetFlags.OwnerOnly)]
    void Fire(Vector3 aim,bool ads)
    {
        if(!Farm.Active || !Standing || Ammo<=0 || Reloading>0 || Time.Now<nextShot || !(Vector3.Dot(Pc.EyeAngles.Forward,aim)>.62f) || !(aim.Length<1.01f)) return;
        var g=Spec;
        nextShot=Time.Now+g.Delay*.97f;
        if(Slot!=2 || Weapon==14) Ammo=--clip[Slot];
        Vector3 eye=Pc.EyePosition, end=eye;
        for(int i=0;i<g.Pellets;i++)
        {
            var dir=(aim+Vector3.Random*g.Spread*(ads?.55f:1)*(Slot==0 && Upgrades>0?.86f:1)).Normal;
            var tr=Scene.Trace.Ray(eye,eye+dir*(Slot==2?112:6500)).IgnoreGameObjectHierarchy(GameObject).HitTriggers().Run();
            end=tr.EndPosition;
            if(Weapon==12){FarmUnit.Explode(Farm,end,190,g.Damage,this);break;}
            var ally=tr.GameObject?.Components.GetInAncestorsOrSelf<Farmer>();
            var unit=tr.GameObject?.Components.GetInAncestorsOrSelf<FarmUnit>();
            int damage=(int)(g.Damage*(Slot==0 && Upgrades>=3?1.08f:1));
            if(ally!=null && ally!=this) ally.Hurt(damage,NameTag);
            if(unit!=null)
            {
                if(unit.Hostile) Hits++;
                if(Job==1 && ads) damage=(int)(damage*(1+A*.06f));
                if(Job==4 && Slot==2) damage+=C*8;
                if(unit.Kind=="Ship" && Job==1) damage+=B*8;
                unit.Damage(damage,this,end);
            }
        }
        Report(eye,end,Weapon);
    }
    [Rpc.Broadcast(NetFlags.HostOnly)]
    void Report(Vector3 start,Vector3 end,int id)
    {
        Sound.Play(Farm.Rules.Guns[id].Sound,start);
        flash=Time.Now+.065f;
        if(Farm.Rules.Guns[id].Slot==2 || !Farm.Save.Flash) return;
        var line=Shape(Farm,null,(start+end)*.5f,new(start.Distance(end),.43f,.43f),new Color(3,1.3f,.21f));
        line.WorldRotation=Rotation.LookAt(end-start);
        line.Components.Create<HarvestFade>();
    }
    [Rpc.Host(NetFlags.OwnerOnly)]
    void Action(int action)
    {
        var f=Farm;
        if(!f.Active || !Standing || Time.Now<NextUse) return;
        NextUse=Time.Now+.35f;
        var tr=Scene.Trace.Ray(Pc.EyePosition,Pc.EyePosition+Pc.EyeAngles.Forward*1350).IgnoreGameObjectHierarchy(GameObject).HitTriggers().Run();
        if(action==0 && Grenades>0){ Grenades--; f.Spawn("Dynamite",tr.EndPosition,1,Job==3?400+A*35:325); }
        if(action==2 && f.Traps>0)
        {
            var spot=f.All("Trap").OrderBy(m=>m.WorldPosition.Distance(WorldPosition)).First();
            if(spot.WorldPosition.Distance(WorldPosition)<180 && !f.Units.Any(u=>u.Kind=="Trap" && u.WorldPosition.Distance(spot.WorldPosition)<20))
            {f.Traps--;f.Spawn("Trap",spot.WorldPosition,1);}
        }
        if(action!=1 || Ability>0) return;
        Ability=45;
        switch(Job)
        {
            case 0:
                var t=f.Units.Where(u=>u.Kind is "Turret" or "Harvester").OrderBy(u=>u.WorldPosition.Distance(WorldPosition)).FirstOrDefault();
                if(t!=null && t.WorldPosition.Distance(WorldPosition)<260) t.Boost=14+B*2;
                else f.Spawn("Turret",WorldPosition+Pc.EyeAngles.Forward.WithZ(0).Normal*65,160+A*20);
                break;
            case 1: foreach(var p in f.Team) p.Tracking=14+A; break;
            case 2: f.Spawn("Cloud",WorldPosition,1,5+A); break;
            case 3: f.Spawn("Dynamite",tr.EndPosition,1,720+A*55+C*20);break;
            case 4:
                var target=tr.GameObject?.Components.GetInAncestorsOrSelf<Farmer>();
                var alien=tr.GameObject?.Components.GetInAncestorsOrSelf<FarmUnit>();
                var pos=WorldPosition+Pc.EyeAngles.Forward.WithZ(0).Normal*74;
                if(target!=null) target.ReturnTo(pos);
                else if(alien?.Kind=="Alien" && (alien.Type!=9 || C==5)) alien.WorldPosition=pos;
                else Ability=0;
                break;
        }
    }
    protected override void OnPreRender()
    {
        var f=Farm;
        if(!f.IsValid() || f.Rules==null || !Scene.Camera.IsValid()) return;
        if(!IsProxy && Dead)
        {
            var watch=f.Team.FirstOrDefault(x=>x.Standing);
            if(watch!=null){Scene.Camera.WorldPosition=watch.Pc.EyePosition;Scene.Camera.WorldRotation=watch.Pc.EyeAngles.ToRotation();}
        }
        if(!Standing || !f.Active){if(gun.IsValid()) gun.Enabled=false;return;}
        if(!gun.IsValid() || shown!=Weapon)
        {
            if(gun.IsValid()) gun.Destroy();
            gun=new GameObject(true,Spec.Name);gun.NetworkMode=NetworkMode.Never;shown=Weapon;
            muzzle=FarmVisuals.Equip(f,gun,Weapon);
        }
        gun.Enabled=true;muzzle.Enabled=Slot!=2 && f.Save.Flash && Time.Now<flash;
        var rot=Pc.EyeAngles.ToRotation();
        bool first=!IsProxy && !Pc.ThirdPerson;
        if(!IsProxy) Scene.Camera.FieldOfView=f.Save.Fov*(Input.Down("Attack2")?(Weapon==7?.32f:.76f):1);
        bool aiming=first && Input.Down("Attack2") && Slot!=2;
        float kick=Math.Clamp((flash-Time.Now)/.065f,0,1);
        float tilt=Reloading>0?MathF.Sin(MathF.PI*Reloading/Math.Max(.1f,Spec.Reload)):0;
        float sway=first && !aiming?MathF.Sin(Time.Now*2.35f)*.16f:0;
        // Walk bob: scales with ground speed, quicker when sprinting.
        float speed=Math.Clamp(Pc.Velocity.WithZ(0).Length/290f,0,1);
        bobPhase+=Time.Delta*(7+speed*6)*(speed>.05f?1:0);
        float bobUp=first && !aiming?MathF.Abs(MathF.Sin(bobPhase))*.9f*speed:0;
        float bobSide=first && !aiming?MathF.Sin(bobPhase)*.7f*speed:0;
        gun.WorldPosition=Pc.EyePosition+rot.Forward*((first?(Slot==1?17:24):24)-2*kick)
            +rot.Right*((aiming?0:first?6.5f:9)+bobSide)-rot.Up*((aiming?2.45f:first?5.4f:12)+sway+tilt*3+bobUp);
        gun.WorldRotation=rot*Rotation.From(new Angles(tilt*31-kick*7,Slot==2?kick*42:0,tilt*44));
        if(Pc.Renderer.IsValid() && Pc.Renderer.Animation.Graph is not null) Pc.Renderer.Animation.Parameters.TrySet("holdtype",Weapon is 0 or 4 or 10?"shotgun":Slot==0?"rifle":Slot==1?"pistol":"melee_weapons");
    }
    protected override void OnDestroy(){if(gun.IsValid()) gun.Destroy();}
}
public sealed class HarvestFade : Component
{
    float life=.065f;
    protected override void OnUpdate(){life-=Time.Delta;if(life<=0)GameObject.Destroy();}
}
