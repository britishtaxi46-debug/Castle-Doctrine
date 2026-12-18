using System;

public sealed class HarvestDirector
{
    readonly FarmMatch f;
    public HarvestDirector(FarmMatch match){f=match;}
    public int Population=>f.Units.Count(x=>x.Kind=="Alien");
    public int Cap=>f.Rules.Cap+8*(f.Count-1);
    public int Heavy(int hp)=>(int)(hp*(1+.35f*(f.Count-1))*f.Tier.Health);
    float elapsed,think,phaseEnd,shipAt,eventAt,eventEnd,storm;
    int last=-1,shipLane,events,deliveries;
    bool brute;
    readonly List<string> used=new();
    public void Begin()
    {
        if(f.Night==1)used.Clear();
        elapsed=think=events=deliveries=0; brute=false;
        shipAt=35;eventAt=72;phaseEnd=38;
        f.Pace="Build"; f.Stress=0; f.Budget=4;
    }
    public void Alien(int id,Vector3 pos)
    {
        int baseHp=f.Rules.Aliens[id].Health;
        int hp=id==9?Heavy(baseHp):(int)(baseHp*(1+.1f*(f.Count-1))*f.Tier.Health);
        f.Spawn("Alien",pos,hp,id);
    }
    int Lane(bool hidden)
    {
        var choices=f.All("Ground").Where(m=>m.Index!=last && f.Team.All(p=>p.WorldPosition.Distance(m.WorldPosition)>440 &&
            (!hidden || !p.Standing || Vector3.Dot(p.Pc.EyeAngles.Forward,(m.WorldPosition-p.WorldPosition).Normal)<.45f ||
            f.Scene.Trace.Ray(p.Pc.EyePosition,m.WorldPosition+Vector3.Up*28).IgnoreGameObjectHierarchy(p.GameObject).Run().Hit))).ToArray();
        return choices.Length==0?-1:choices[Game.Random.Int(0,choices.Length-1)].Index;
    }
    public void Tick()
    {
        elapsed+=Time.Delta;
        if(elapsed<think)return;
        think=elapsed+.5f;
        var team=f.Team.ToArray();
        if(team.Length==0)return;
        float strain=team.Average(p=>!p.Standing?1f:Math.Clamp((100-p.Hp)*.006f+(p.Reserve==0?.17f:0)+f.Units.Count(u=>u.Kind=="Alien" && u.WorldPosition.Distance(p.WorldPosition)<260)*.065f,0,1));
        f.Stress+=Math.Clamp(strain-f.Stress,-.024f,.09f);
        if(elapsed>=phaseEnd || (f.Stress>.78f && f.Pace=="Peak"))
        {
            f.Pace=f.Pace=="Relax"?"Build":f.Pace=="Build" && f.Stress<.6f?"Peak":"Relax";
            phaseEnd=elapsed+(f.Pace=="Relax"?Game.Random.Int(15,30):f.Pace=="Peak"?24:38);
        }
        float rate=f.Rules.Income*f.Tier.Budget*(1+.6f*(f.Count-1))*(1+.27f*(f.Night-1));
        f.Budget=Math.Min(65,f.Budget+.5f*rate*(f.Pace=="Peak"?1.65f:f.Pace=="Relax"?.12f:1)*(1-.5f*f.Stress));
        if(elapsed>=shipAt && (f.Night>1 || deliveries<2))
        {
            if(f.Warning=="")
            {
                shipLane=Lane(false);if(shipLane<0)shipLane=0;
                f.Warning="INBOUND  /  "+new[]{"E","NE","N","NW","W","SW","S","SE"}[shipLane];
                shipAt=elapsed+(f.Units.Any(x=>x.Kind=="Radio")?16:7);
            }
            else
            {
                f.Spawn("Ship",f.Pos("Entry",shipLane),Heavy(f.Rules.ShipHealth),shipLane);
                if(f.Night>=3 && deliveries%2==0){int other=(shipLane+4)%8;f.Spawn("Ship",f.Pos("Entry",other),Heavy(f.Rules.ShipHealth),other);}
                deliveries++;f.Warning="";shipAt=elapsed+(f.Night==1?130:f.Night==2?95:70);
            }
        }
        if(f.Phase==Season.Night) Weather();
        if(Population>=Cap)return;
        int lane=Lane(true);
        if(lane<0){f.LastSpawn="All lanes visible";return;}
        if(!brute && (f.Endless?f.Night%5==0:f.Night>=2) && f.Clock<52 && f.Phase==Season.Night)
        {Alien(9,f.Pos("Ground",lane));brute=true;return;}
        if(f.Budget<2 || f.Pace=="Relax" && f.Budget<5)return;
        int max=f.Night==1 && elapsed<f.Rules.Nights[0]*.5f?2:9;
        var available=Enumerable.Range(0,max).Where(i=>{
            var a=f.Rules.Aliens[i];
            return a.Night<=f.Night+(f.Difficulty>=2?1:0) && a.Cost<=f.Budget && (i<3 || f.Stress<.57f && f.Units.Count(u=>u.Kind=="Alien" && u.Type==i)<2);
        }).ToArray();
        if(available.Length==0)return;
        int id=available[Game.Random.Int(0,available.Length-1)];
        last=lane;f.Budget-=f.Rules.Aliens[id].Cost;
        Alien(id,f.Pos("Ground",lane));
        f.LastSpawn=f.Rules.Aliens[id].Name+" / concealed lane "+lane;
    }
    void Weather()
    {
        if(elapsed>=eventEnd)f.EventName="";
        if(elapsed>=eventAt && f.Pace!="Peak" && events<(f.Night>=3 || f.Difficulty>=2?2:1))
        {
            var names=new[]{"Blackout","Thunderstorm","Flooding","Twister"}.Where(s=>!used.Contains(s) && (s!="Flooding" || f.All("Flood").Any())).ToArray();
            if(names.Length==0){used.Clear();return;}
            f.EventName=names[Game.Random.Int(0,names.Length-1)];
            used.Add(f.EventName);events++;eventAt=elapsed+103;eventEnd=elapsed+32;
            if(f.EventName=="Twister") f.Spawn("Twister",f.Pos("Ground",4),1);
        }
        if(f.EventName=="Thunderstorm" && elapsed>=storm)
        {
            storm=elapsed+5;
            var p=f.Team.OrderBy(_=>Game.Random.Float(0,1)).First();
            f.Spawn("Strike",p.WorldPosition,1,85);
        }
    }
}
