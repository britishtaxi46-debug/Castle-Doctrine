using System;

[AssetType(Name="Farm rules", Extension="farm", Category="Harvest")]
public sealed partial class FarmRules : GameResource
{
    [Property] public string Title { get; set; }
    [Property] public string Box { get; set; }
    [Property] public string Orb { get; set; }
    [Property] public string Blast { get; set; }
    [Property] public string Beam { get; set; }
    [Property] public Gun[] Guns { get; set; }
    [Property] public Species[] Aliens { get; set; }
    [Property] public Tier[] Difficulties { get; set; }
    [Property] public Plan[] Plans { get; set; }
    /// <summary>Playable maps. Each scene needs its own FarmMatch and full marker set (see FarmMatch.Issues).</summary>
    [Property] public FarmMap[] Maps { get; set; }
    [Property] public string[] Jobs { get; set; }
    [Property] public int[] Rewards { get; set; }
    [Property] public int[] Prep { get; set; }
    [Property] public int[] Nights { get; set; }
    [Property] public int ShipHealth { get; set; }
    [Property] public int EngineHealth { get; set; }
    [Property] public int ShipBonus { get; set; }
    [Property] public int Cap { get; set; }
    [Property] public float Income { get; set; }
    [Property] public float Revive { get; set; }
    [Property] public int WallHealth { get; set; }
    [Property] public int BoardHealth { get; set; }
    [Property] public int TrapDamage { get; set; }
    [Property] public int BossHealth { get; set; }
    [Property] public int StartingCoins { get; set; }
}
public class Gun
{
    [Property] public string Name { get; set; }
    [Property] public int Slot { get; set; }
    [Property] public int Level { get; set; }
    [Property] public int Price { get; set; }
    [Property] public int Damage { get; set; }
    [Property] public int Mag { get; set; }
    [Property] public int Pellets { get; set; }
    [Property] public float Delay { get; set; }
    [Property] public float Reload { get; set; }
    [Property] public float Spread { get; set; }
    [Property] public float Kick { get; set; }
    [Property] public string Sound { get; set; }
}
public class Species
{
    [Property] public string Name { get; set; }
    [Property] public int Health { get; set; }
    [Property] public int Damage { get; set; }
    [Property] public int Speed { get; set; }
    [Property] public int Cost { get; set; }
    [Property] public int Night { get; set; }
}
public class Tier
{
    [Property] public string Name { get; set; }
    [Property] public float Budget { get; set; }
    [Property] public float Damage { get; set; }
    [Property] public float Health { get; set; }
    [Property] public float Reward { get; set; }
}
public class FarmMap
{
    [Property] public string Name { get; set; }
    [Property, ResourceType("scene")] public string Scene { get; set; }
    [Property, TextArea] public string Description { get; set; }
    /// <summary>Material icon name shown on the map card.</summary>
    [Property] public string Icon { get; set; } = "map";
}
public class Plan
{
    [Property] public string Name { get; set; }
    [Property] public int Price { get; set; }
    [Property] public int Points { get; set; }
}
public sealed class FarmMarker : Component
{
    [Property] public string Kind { get; set; }
    [Property] public int Index { get; set; }
    [Property] public Vector3 Size { get; set; }
    [Property] public string Tint { get; set; }
}

