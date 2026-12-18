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
        {
            var path=night?"materials/skybox/skybox_dark_01.vmat":"materials/skybox/skybox_sunrise_01.vmat";
            if(sky.SkyMaterial?.Name!=path) sky.SkyMaterial=Material.Load(path);
            sky.Tint=night?new Color(.26f,.39f,.68f):new Color(1,.86f,.76f);
        }
    }
}
