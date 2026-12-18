using System;

public sealed class FarmProfile
{
    const string File="harvest-v1.json";
    public int Version { get; set; }=1;
    public int Coins { get; set; }
    public int Job { get; set; }
    public int Slot { get; set; }
    public int Highest { get; set; }=1;
    public int Unlocked { get; set; }=1;
    public int Map { get; set; }
    public int Difficulty { get; set; }
    public float Music { get; set; }=.6f;
    public int Wins { get; set; }
    public int[] Best { get; set; }=new int[5];
    public int[] XP { get; set; }=new int[5];
    public int[] Prestige { get; set; }=new int[5];
    public int[][] Kits { get; set; }=Enumerable.Range(0,15).Select(i=>new[]{0,1,2}).ToArray();
    public List<int> Owned { get; set; }=new(){0,1,2,3};
    public int[] Mods { get; set; }=new int[15];
    public int[] Skills { get; set; }=new int[15];
    public bool Third { get; set; }
    public bool Left { get; set; }
    public float Fov { get; set; }=85;
    public float Sensitivity { get; set; }=1;
    public bool Flash { get; set; }=true;
    public string Run { get; set; }="";
    public int Paid { get; set; }
    public bool Won { get; set; }
    [System.Text.Json.Serialization.JsonIgnore]
    public int[] Kit => Kits[Job*3+Slot];
    public int Level(int j)
    {
        int xp=XP[j],l=1;
        while(l<30 && xp>=300+100*l) xp-=300+100*l++;
        return l;
    }
    [System.Text.Json.Serialization.JsonIgnore]
    public int Free => Level(Job)-1-Enumerable.Range(0,3).Sum(i=>{int n=Skills[Job*3+i];return n*(n+1)/2;});
    public static FarmProfile Load(FarmRules r)
    {
        foreach(string path in new[]{File,File+".bak"})
        {
            try
            {
                if(!FileSystem.Data.FileExists(path)) continue;
                var p=FileSystem.Data.ReadJson<FarmProfile>(path);
                if(p?.Version==1 && p.Job>=0 && p.Job<5 && p.Kits.Length==15 && p.XP.Length==5 && p.Owned!=null && p.Skills.Length==15 && p.Kit.Length==3 && p.Kit.All(id=>id>=0 && id<r.Guns.Length))
                {
                    // Saves from the five-tier era: clamp to the four current tiers.
                    int top=r.Difficulties.Length-1;
                    p.Unlocked=Math.Clamp(p.Unlocked,1,top);
                    p.Difficulty=Math.Clamp(p.Difficulty,0,p.Unlocked);
                    if(p.Best.Length<r.Difficulties.Length)p.Best=new int[r.Difficulties.Length];
                    return p;
                }
            }
            catch(Exception e){Log.Warning(e.Message);}
        }
        return new FarmProfile{Coins=r.StartingCoins};
    }
    public void Store()
    {
        FileSystem.Data.WriteJson(File,this);
        FileSystem.Data.WriteJson(File+".bak",this);
    }
    public void Buy(FarmRules r,int id)
    {
        var g=r.Guns[id];
        if(!Owned.Contains(id))
        {
            if(Highest<g.Level || Coins<g.Price) return;
            Coins-=g.Price; Owned.Add(id);
        }
        Kit[g.Slot]=id;
        Store();
    }
}
