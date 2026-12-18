using System;

public static class FarmArt
{
    public static readonly Color Red=new(.62f,.105f,.066f), Cream=new(.96f,.79f,.5f), Dark=new(.072f,.095f,.126f),
        Gold=new(1,.54f,.065f), Glow=new(.25f,2.4f,1.23f), Oak=new(.42f,.22f,.095f), Violet=new(.29f,.13f,.46f);
    public static GameObject Shape(FarmMatch f,GameObject parent,Vector3 at,Vector3 size,Color tint,bool ball=false,bool solid=false,float pitch=0)
    {
        var g=new GameObject(true,"Detail");
        g.NetworkMode=NetworkMode.Never;
        if(parent.IsValid()) g.Parent=parent;
        g.LocalPosition=at;
        g.LocalRotation=Rotation.FromPitch(pitch);
        g.LocalScale=size/50;
        var model=g.Components.Create<ModelRenderer>();
        model.Model=Model.Load(ball?f.Rules.Orb:f.Rules.Box);
        model.Tint=tint;
        if(solid) g.Components.Create<BoxCollider>().Scale=Vector3.One*50;
        return g;
    }
    public static void Defenses(FarmMatch f)
    {
        foreach(var m in f.Marks.Where(x=>x.Kind is "Wall" or "Window" or "Door" or "Med" or "Ammo" or "Generator"))
            f.Spawn(m.Kind,m.WorldPosition,m.Kind=="Wall"?f.Rules.WallHealth:350,m.Index,m.Size);
    }
    public static void Sky(FarmMatch f)
    {
        bool night=f.Fighting || f.Phase==Season.Lost;
        var cam=f.Scene.Camera;
        if(!cam.IsValid()) return;
        cam.BackgroundColor=night?new Color(.024f,.035f,.1f):new Color(.89f,.51f,.31f);
        var sun=f.Scene.GetAllComponents<DirectionalLight>().FirstOrDefault(x=>x.GameObject.Name=="Directional Light");
        if(sun.IsValid()) sun.LightColor=night?new Color(.22f,.32f,.62f):new Color(1,.73f,.52f);
        var ambient=f.Scene.GetAllComponents<AmbientLight>().FirstOrDefault();
        if(ambient.IsValid()) ambient.Color=night?new Color(.13f,.15f,.25f):new Color(.34f,.35f,.44f);
        var mist=f.Scene.GetAllComponents<Fog>().FirstOrDefault();
        if(mist.IsValid())mist.Color=night?new Color(.06f,.14f,.25f,.59f):new Color(.89f,.55f,.34f,.42f);
        if(!f.Active)
        {
            cam.FieldOfView=80;
            cam.WorldPosition=f.Pos("Camera")+Vector3.Left*MathF.Sin(Time.Now*.12f)*38;
            cam.WorldRotation=Rotation.LookAt(f.Pos("House")+Vector3.Left*260-Vector3.Forward*305+Vector3.Up*112-cam.WorldPosition);
        }
    }
}

