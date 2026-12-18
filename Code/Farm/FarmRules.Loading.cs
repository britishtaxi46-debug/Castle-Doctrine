using System;

public sealed partial class FarmRules
{
    public bool CanPlay() => !string.IsNullOrWhiteSpace(Title)
        && Jobs?.Length==5 && Guns?.Length>=15 && Guns.All(g=>g!=null)
        && Aliens?.Length>=10 && Aliens.All(a=>a!=null)
        && Difficulties?.Length==4 && Difficulties.All(d=>d!=null)
        && Plans?.Length>=11 && Plans.All(p=>p!=null)
        && Nights?.Length>=3 && Prep?.Length>=3 && Rewards?.Length>=4
        && !string.IsNullOrEmpty(Box) && !string.IsNullOrEmpty(Orb);

    public static FarmRules Resolve(string path)
    {
        var compiled=ResourceLibrary.Get<FarmRules>(path);
        if(compiled?.CanPlay()==true) return compiled;
        // A registered resource can exist before its compiled fields are populated.
        try
        {
            if(FileSystem.Mounted.FileExists(path))
            {
                var source=new FarmRules();
                source.LoadFromJson(FileSystem.Mounted.ReadAllText(path));
                if(source.CanPlay()) return source;
            }
        }
        catch(Exception e){ Log.Warning($"Cannot read {path}: {e.Message}"); }
        Log.Warning($"No complete rules at {path}. Using built-in farm defaults.");
        return Defaults();
    }

    // Emergency defaults from the original harvest.farm. Valid edited resources always win.
    static FarmRules Defaults() => new()
    {
        Title = "Farm Defense",
        Box = "models/dev/box.vmdl",
        Orb = "models/dev/sphere.vmdl",
        Blast = "sounds/effects/explosion/explosion_small.sound",
        Beam = "weapons/physgun/sounds/gravgun.shoot.launch.sound",
        StartingCoins = 500,
        Cap = 25,
        Income = 1.75f,
        Revive = 4,
        WallHealth = 550,
        BoardHealth = 105,
        TrapDamage = 220,
        BossHealth = 14500,
        ShipHealth = 6000,
        EngineHealth = 2000,
        ShipBonus = 15,
        Rewards = [160,
            200,
            240,
            300],
        Prep = [120,
            80,
            80],
        Nights = [255,
            270,
            285],
        Jobs = ["Mechanic",
            "Hunter",
            "Vet",
            "Demolisher",
            "Rancher"],
        Guns = [new() { Name = "Pump shotgun", Slot = 0, Level = 1, Price = 0, Damage = 19, Mag = 6, Pellets = 9, Delay = 0.78f, Reload = 2.4f, Spread = 0.069f, Kick = 3, Sound = "weapons/magnum/sounds/revolver_shoot.sound" },
            new() { Name = "Farm pistol", Slot = 1, Level = 1, Price = 0, Damage = 36, Mag = 14, Pellets = 1, Delay = 0.21f, Reload = 1.3f, Spread = 0.014f, Kick = 0.85f, Sound = "weapons/usp/sounds/glock_shoot.sound" },
            new() { Name = "Pitchfork", Slot = 2, Level = 1, Price = 0, Damage = 95, Mag = 1, Pellets = 1, Delay = 0.58f, Reload = 0, Spread = 0, Kick = 0.4f, Sound = "weapons/physgun/sounds/gravgun.shoot.pull.sound" },
            new() { Name = "Hunting rifle", Slot = 0, Level = 1, Price = 0, Damage = 136, Mag = 5, Pellets = 1, Delay = 0.8f, Reload = 2, Spread = 0.005f, Kick = 2.6f, Sound = "weapons/magnum/sounds/revolver_shoot.sound" },
            new() { Name = "Sawed-off", Slot = 1, Level = 3, Price = 600, Damage = 26, Mag = 2, Pellets = 12, Delay = 0.32f, Reload = 2.2f, Spread = 0.11f, Kick = 4, Sound = "weapons/magnum/sounds/revolver_shoot.sound" },
            new() { Name = "Revolver", Slot = 1, Level = 4, Price = 700, Damage = 95, Mag = 6, Pellets = 1, Delay = 0.4f, Reload = 2.3f, Spread = 0.011f, Kick = 2, Sound = "weapons/magnum/sounds/revolver_shoot.sound" },
            new() { Name = "SMG", Slot = 0, Level = 5, Price = 900, Damage = 23, Mag = 32, Pellets = 1, Delay = 0.072f, Reload = 1.75f, Spread = 0.043f, Kick = 0.55f, Sound = "weapons/mp5/sounds/mp5_shoot.sound" },
            new() { Name = "Scoped rifle", Slot = 0, Level = 8, Price = 2200, Damage = 320, Mag = 4, Pellets = 1, Delay = 1.12f, Reload = 2.7f, Spread = 0.002f, Kick = 4, Sound = "weapons/magnum/sounds/revolver_shoot.sound" },
            new() { Name = "AK-47", Slot = 0, Level = 10, Price = 2500, Damage = 51, Mag = 30, Pellets = 1, Delay = 0.11f, Reload = 2.1f, Spread = 0.022f, Kick = 1, Sound = "weapons/m4a1/sounds/m4a1_shoot.sound" },
            new() { Name = "Carbine", Slot = 0, Level = 12, Price = 2800, Damage = 39, Mag = 30, Pellets = 1, Delay = 0.09f, Reload = 1.8f, Spread = 0.012f, Kick = 0.7f, Sound = "weapons/m4a1/sounds/m4a1_shoot.sound" },
            new() { Name = "Auto shotgun", Slot = 0, Level = 15, Price = 3000, Damage = 17, Mag = 10, Pellets = 8, Delay = 0.29f, Reload = 3, Spread = 0.08f, Kick = 2, Sound = "weapons/magnum/sounds/revolver_shoot.sound" },
            new() { Name = "Light machine gun", Slot = 0, Level = 18, Price = 4500, Damage = 48, Mag = 90, Pellets = 1, Delay = 0.09f, Reload = 4, Spread = 0.036f, Kick = 0.86f, Sound = "weapons/m4a1/sounds/m4a1_shoot.sound" },
            new() { Name = "Grenade launcher", Slot = 0, Level = 22, Price = 5000, Damage = 350, Mag = 4, Pellets = 1, Delay = 0.86f, Reload = 3.2f, Spread = 0.02f, Kick = 3, Sound = "weapons/mp5/sounds/mp5_grenade_launcher_shoot.sound" },
            new() { Name = "Wood axe", Slot = 2, Level = 3, Price = 400, Damage = 185, Mag = 1, Pellets = 1, Delay = 0.86f, Reload = 0, Spread = 0, Kick = 1, Sound = "weapons/physgun/sounds/gravgun.shoot.pull.sound" },
            new() { Name = "Chainsaw", Slot = 2, Level = 12, Price = 1500, Damage = 42, Mag = 90, Pellets = 1, Delay = 0.09f, Reload = 3, Spread = 0, Kick = 0.3f, Sound = "weapons/mp5/sounds/mp5_shoot.sound" }],
        Aliens = [new() { Name = "Grub", Health = 60, Damage = 8, Speed = 151, Cost = 2, Night = 1 },
            new() { Name = "Trooper", Health = 120, Damage = 11, Speed = 92, Cost = 4, Night = 1 },
            new() { Name = "Ripper", Health = 160, Damage = 22, Speed = 125, Cost = 4, Night = 1 },
            new() { Name = "Abductor", Health = 350, Damage = 6, Speed = 94, Cost = 12, Night = 2 },
            new() { Name = "Leaper", Health = 250, Damage = 9, Speed = 152, Cost = 9, Night = 2 },
            new() { Name = "Spitter", Health = 200, Damage = 16, Speed = 80, Cost = 8, Night = 1 },
            new() { Name = "Burster", Health = 220, Damage = 70, Speed = 122, Cost = 6, Night = 1 },
            new() { Name = "Shieldbearer", Health = 450, Damage = 12, Speed = 68, Cost = 14, Night = 2 },
            new() { Name = "Saboteur", Health = 180, Damage = 28, Speed = 146, Cost = 9, Night = 2 },
            new() { Name = "Brute", Health = 3000, Damage = 44, Speed = 78, Cost = 42, Night = 2 }],
        Difficulties = [new() { Name = "Normal", Budget = 1, Damage = 1, Health = 1, Reward = 1 },
            new() { Name = "Hard", Budget = 1.3f, Damage = 1.35f, Health = 1.15f, Reward = 1.5f },
            new() { Name = "Very Hard", Budget = 1.6f, Damage = 1.75f, Health = 1.3f, Reward = 2.25f },
            new() { Name = "Impossible", Budget = 2, Damage = 2.25f, Health = 1.5f, Reward = 3.5f }],
        Maps = [new() { Name = "Harvest Hollow", Scene = "scenes/harvest.scene", Description = "A lone farmhouse in the valley, fenced fields on every side.", Icon = "agriculture" }],
        Plans = [new() { Name = "Crop harvester", Price = 100, Points = 2 },
            new() { Name = "Lumber delivery", Price = 75, Points = 1 },
            new() { Name = "Trap crate", Price = 80, Points = 1 },
            new() { Name = "Ammo crate", Price = 60, Points = 1 },
            new() { Name = "Med cabinet", Price = 60, Points = 1 },
            new() { Name = "Floodlights", Price = 50, Points = 1 },
            new() { Name = "Scarecrow", Price = 40, Points = 1 },
            new() { Name = "Backup generator", Price = 120, Points = 2 },
            new() { Name = "Auto turret", Price = 250, Points = 3 },
            new() { Name = "Flak gun", Price = 400, Points = 4 },
            new() { Name = "Warning radio", Price = 70, Points = 1 }]
    };
}
