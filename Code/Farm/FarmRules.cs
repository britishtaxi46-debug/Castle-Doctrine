using System;

[AssetType(Name="Farm rules", Extension="farm", Category="Harvest")]
public sealed class FarmRules : GameResource
{
    public string Title { get; set; }
    public string Box { get; set; }
    public string Orb { get; set; }
    public string Blast { get; set; }
    public string Beam { get; set; }
    public Gun[] Guns { get; set; }
    public Species[] Aliens { get; set; }
    public Tier[] Difficulties { get; set; }
    public Plan[] Plans { get; set; }
    public string[] Jobs { get; set; }
    public int[] Rewards { get; set; }
    public int[] Prep { get; set; }
    public int[] Nights { get; set; }
    public int ShipHealth { get; set; }
    public int EngineHealth { get; set; }
    public int ShipBonus { get; set; }
    public int Cap { get; set; }
    public float Income { get; set; }
    public float Revive { get; set; }
    public int WallHealth { get; set; }
    public int BoardHealth { get; set; }
    public int TrapDamage { get; set; }
    public int BossHealth { get; set; }
    public int StartingCoins { get; set; }
}
public class Gun
{
    public string Name { get; set; }
    public int Slot { get; set; }
    public int Level { get; set; }
    public int Price { get; set; }
    public int Damage { get; set; }
    public int Mag { get; set; }
    public int Pellets { get; set; }
    public float Delay { get; set; }
    public float Reload { get; set; }
    public float Spread { get; set; }
    public float Kick { get; set; }
    public string Sound { get; set; }
}
public class Species
{
    public string Name { get; set; }
    public int Health { get; set; }
    public int Damage { get; set; }
    public int Speed { get; set; }
    public int Cost { get; set; }
    public int Night { get; set; }
}
public class Tier
{
    public string Name { get; set; }
    public float Budget { get; set; }
    public float Damage { get; set; }
    public float Health { get; set; }
    public float Reward { get; set; }
}
public class Plan
{
    public string Name { get; set; }
    public int Price { get; set; }
    public int Points { get; set; }
}
public sealed class FarmMarker : Component
{
    [Property] public string Kind { get; set; }
    [Property] public int Index { get; set; }
    [Property] public Vector3 Size { get; set; }
    [Property] public string Tint { get; set; }
}
