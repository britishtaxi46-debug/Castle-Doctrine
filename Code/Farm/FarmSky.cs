// Flatgrass supplies a bright daylight rig. Keep its skydome, but use the farm's sun.
public sealed class FarmSky : Component, Component.ExecuteInEditor
{
    float next;
    protected override void OnUpdate()
    {
        if(Time.Now<next)return;
        next=Time.Now+.35f;
        foreach(var light in Components.GetAll<DirectionalLight>()) light.Enabled=false;
        var match=Scene.GetAllComponents<FarmMatch>().FirstOrDefault();
        bool night=match!=null && (match.Fighting || match.Phase==Season.Lost);
        foreach(var sky in Components.GetAll<SkyBox2D>())
            sky.Tint=night?new Color(.025f,.045f,.15f):new Color(1,.72f,.55f);
    }
}
