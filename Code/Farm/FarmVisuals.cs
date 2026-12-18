using System;

public static class FarmVisuals
{
    const string Props="farm/props/";
    static readonly string[] Firearms={
        "shotgun/w_spaghellim4", "usp/w_usp", "", "m700/w_m700", "shotgun/w_spaghellim4",
        "magnum/w_magnum", "mp5/w_mp5", "m700/w_m700", "m4a1/w_m4a1", "m4a1/w_m4a1",
        "shotgun/w_spaghellim4", "m4a1/w_m4a1", "rpg/w_recoillessrifle", "", ""
    };
    public static GameObject Mesh(GameObject root,string name,Vector3 position,float scale,Color color)
    {
        string path=name.StartsWith("weapons/")?name:Props+name;
        var go=new GameObject(true,name);
        go.NetworkMode=NetworkMode.Never;go.Parent=root;
        go.LocalPosition=position;go.LocalScale=Vector3.One*scale;go.LocalRotation=Rotation.Identity;
        var mr=go.Components.Create<ModelRenderer>();
        mr.Model=Model.Load(path+".vmdl");
        mr.Tint=color;
        return go;
    }
    public static GameObject Surface(GameObject go,string material)
    {
        go.Components.Get<ModelRenderer>().MaterialOverride=Material.Load("farm/surfaces/"+material+".vmat");
        return go;
    }
    public static GameObject Equip(FarmMatch f, GameObject root,int id)
    {
        if(id==2 || id==13)
        {
            var tool=Mesh(root,id==2?"fork":"axe",Vector3.Zero,.92f,Color.White);
            tool.LocalRotation=Rotation.FromPitch(id==2?76:24);
        }
        else if(id==14)
        {
            Surface(FarmArt.Shape(f,root,new(-3,0,-1),new(11,7,8),FarmArt.Gold),"steel");
            Surface(FarmArt.Shape(f,root,new(11,0,0),new(22,1,4),FarmArt.Cream),"steel");
            for(int i=1;i<=11;i++)
                foreach(int sign in new[]{-1,1})
                    FarmArt.Shape(f,root,new(i*2,0,sign*2),new(1.2f,1.3f,1.4f),FarmArt.Dark,false,false,34);
            FarmArt.Shape(f,root,new(-5,0,5),new(2,8,2),FarmArt.Dark);
        }
        else
        {
            var part=Mesh(root,"weapons/"+Firearms[id],Vector3.Zero,1,Color.White);
            var renderer=part.Components.Get<ModelRenderer>();
            if(renderer.Model==null || renderer.Model.IsError)
                renderer.Model=Model.Load("weapons/1911/w_1911.vmdl");
            var b=renderer.Model.Bounds;
            float k=id switch{4=>.62f,9=>.87f,11=>1.15f,_=>1};
            part.LocalScale=Vector3.One*k;
            part.LocalPosition=Vector3.Down*b.Maxs.z*k*.82f;
            if(id==7 || id==9)
            {
                Surface(FarmArt.Shape(f,root,new(-3,0,2.4f),new(8,1.8f,1.8f),FarmArt.Dark),"alloy");
                Surface(FarmArt.Shape(f,root,new(-7.1f,0,2.4f),new(.2f,1.3f,1.3f),new Color(.25f,.54f,.6f)),"alloy");
            }
            if(id==11)Surface(FarmArt.Shape(f,root,new(2,0,-6),new(6,5,6),FarmArt.Oak),"steel");
            if(id==8)Surface(FarmArt.Shape(f,root,new(9,0,-1),new(7,2.1f,2),FarmArt.Oak),"oak");
            return Surface(FarmArt.Shape(f,root,new(b.Maxs.x*k+1,0,0),new(6,2,2),Color.White,true),"amber");
        }
        return FarmArt.Shape(f,root,Vector3.Zero,Vector3.One,FarmArt.Dark);
    }
}

public sealed class SurveyOrbit : Component
{
    Vector3 origin;
    protected override void OnStart() => origin=WorldPosition;
    protected override void OnUpdate()
    {
        float t=Time.Now;
        WorldPosition=origin+new Vector3(MathF.Sin(t*.18f)*66,MathF.Cos(t*.11f)*77,MathF.Sin(t*.74f)*21);
        WorldRotation=Rotation.From(new Angles(8,112+MathF.Sin(t*.12f)*14,-13+MathF.Cos(t*.37f)*3));
    }
}
