using System;

public sealed partial class FarmUnit
{
    Vector3 velocity;
    Farmer targetPlayer;
    FarmUnit objective;
    int dropped;
    float blocked;
    void Think()
    {
        if(Time.Now<next) return;
        float dt=.095f+(Type%4)*.009f;
        next=Time.Now+dt;
        var data=f.Rules.Aliens[Type];
        if(WorldPosition.z>f.Pos("Field").z+15)
        {
            WorldPosition=WorldPosition.WithZ(Math.Max(f.Pos("House").z,WorldPosition.z-27));
            return;
        }
        targetPlayer=f.Team.Where(p=>p.Standing).OrderBy(p=>WorldPosition.Distance(p.WorldPosition)).FirstOrDefault();
        if(targetPlayer==null) return;
        objective=f.Units.Where(u=>Type switch{
            2 or 6 or 9=>u.Kind is "Wall" or "Generator" or "Turret" || u.Boards>0,
            8=>u.Kind is "Generator" or "Turret",
            0 or 1=>u.Kind=="Decoy" && Near(u,720),_=>false})
            .OrderBy(u=>u.WorldPosition.Distance(WorldPosition)).FirstOrDefault();
        var dest=objective?.WorldPosition??targetPlayer.WorldPosition;
        var delta=(dest-WorldPosition).WithZ(0);
        float dist=delta.Length;
        var dir=delta.Normal;
        if(dist>1) WorldRotation=Rotation.LookAt(dir);
        var eye=WorldPosition+Vector3.Up*32;
        var line=Scene.Trace.Ray(eye,eye+dir*Math.Min(900,dist)).IgnoreGameObjectHierarchy(GameObject).Run();
        var obstacle=line.GameObject?.Components.GetInAncestorsOrSelf<FarmUnit>();
        bool clear=!line.Hit || line.GameObject?.Components.GetInAncestorsOrSelf<Farmer>()!=null;
        int damage=(int)MathF.Ceiling(data.Damage*f.Tier.Damage);
        if(obstacle!=null && line.EndPosition.Distance(eye)<55)
        {
            if(Time.Now>=attack)
            {
                attack=Time.Now+.72f;
                obstacle.Damage(damage*(Type==9?5:2));
                if(Type==6) Damage(Hp);
            }
            return;
        }
        if(objective==null && clear && (Type==1 || Type==5) && dist<740)
        {
            if(Time.Now>=attack)
            {
                attack=Time.Now+(Type==5?4.1f:2.1f);
                var b=f.Spawn("Bolt",eye,1,Type);
                b.velocity=(dest+Vector3.Up*27-eye).Normal*(Type==5?330:495);
                b.attack=damage;
            }
            return;
        }
        if(Type==3 && clear && dist<365 && Time.Now>attack)
        {
            targetPlayer.Snared=.8f;
            targetPlayer.Pull(WorldPosition+dir*56);
            attack=Time.Now+5;
        }
        if(dist<(objective==null?53:76))
        {
            if(Time.Now<attack) return;
            attack=Time.Now+(Type==9?1.5f:1.04f);
            if(objective!=null) objective.Damage(damage*2);
            else {targetPlayer.Hurt(damage,data.Name);if(Type==4)targetPlayer.Snared=.65f;}
            if(Type==6) Damage(Hp);
            return;
        }
        if(!clear && obstacle==null && line.EndPosition.Distance(eye)<52)
        {
            blocked+=dt;
            dir=Vector3.Cross(Vector3.Up,dir)*(Type%2==0?1:-1);
            if(blocked>4 && f.Team.All(p=>Vector3.Dot(p.Pc.EyeAngles.Forward,(WorldPosition-p.WorldPosition).Normal)<.2f))
            {WorldPosition=f.Pos("Ground",Game.Random.Int(0,7));blocked=0;}
        }
        else blocked=0;
        var repel=Vector3.Zero;
        foreach(var x in f.Units.Where(x=>x!=this && x.Kind=="Alien" && Near(x,36)).Take(4)) repel+=(WorldPosition-x.WorldPosition).Normal*.48f;
        float speed=data.Speed*(Type==4 && dist<260?2.45f:Type==9 && dist<340?1.75f:1);
        if(f.EventName=="Flooding" && Math.Abs(WorldPosition.x-f.Pos("Flood").x)<240) speed*=.62f;
        WorldPosition+=(dir+repel).WithZ(0).Normal*Math.Min(dist,dt*speed);
    }
    void Bolt()
    {
        var before=WorldPosition;
        var ray=Scene.Trace.Ray(before,before+velocity*Time.Delta).IgnoreGameObjectHierarchy(GameObject).Run();
        WorldPosition=ray.EndPosition;
        if(!ray.Hit && age<3) return;
        ray.GameObject?.Components.GetInAncestorsOrSelf<Farmer>()?.Hurt((int)attack,"Plasma");
        ray.GameObject?.Components.GetInAncestorsOrSelf<FarmUnit>()?.Damage((int)attack);
        if(Type==5) f.Spawn("Acid",WorldPosition.WithZ(f.Pos("House").z+1),1);
        GameObject.Destroy();
    }
    void Fly()
    {
        if(Kind=="Ship")
        {
            var a=f.Pos("Entry",Type);var b=f.Pos("Hover",Type);
            float t=Math.Clamp(age<12?age/12:age<20?1:1-(age-20)/9,0,1);
            WorldPosition=a+(b-a)*t;
            if(age>12 && age<20 && age>12+dropped*1.1f && f.Director.Population<f.Director.Cap)
            {
                var drop=f.Pos("Drop",Type);
                f.Director.Alien(dropped++%3==0?1:0,drop.WithZ(b.z-65)+Vector3.Left*Game.Random.Float(-55,55));
            }
            if(age>29) GameObject.Destroy();
            return;
        }
        if(Kind=="Wreck")
        {
            WorldPosition+=Vector3.Down*Time.Delta*(age*260);
            if(WorldPosition.z<=f.Pos("House").z+40)
            {
                Explode(f,WorldPosition,270,440);GameObject.Destroy();
            }
            return;
        }
        if(Time.Now<attack) return;
        attack=Time.Now+(Kind=="Hull"?6:3.2f);
        var p=f.Team.Where(x=>x.Standing).OrderBy(_=>Game.Random.Float(0,1)).FirstOrDefault();
        if(p!=null) f.Spawn("Strike",p.WorldPosition,1,Kind=="Hull"?65:85);
    }
}
