using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static CyanPreview.ReferenceContext;
namespace CyanPreview.Editor
{
    public static class SpriteMeshBufferChecks
    {
        static void Check(bool value,string message) { if(!value) throw new Exception(message); }
        public static void Verify() { using(var context=new ReferenceContext(System.IO.Path.GetFullPath("local-data"))) Run(context); }
        public static void Run(ReferenceContext context)
        {
            var root=new GameObject("Reusable mesh regression");
            try
            {
                foreach(string species in new[]{"cyan","white","blue"})
                using(var pet=context.CreatePet(species)) using(var view=new SpriteMeshView(root.transform))
                {
                    foreach(int seed in new[]{9320,1,42,12345})
                    {
                        pet.Generate(seed.ToString()); pet.Pose(.7f,.4f); pet.Draw();
                        view.Refresh(pet); Validate(view,pet);
                        var buffers=(IList)Get(view,"buffers");
                        var vertices=buffers.Cast<object>().Select(b=>Get(b,"Vertices")).ToArray();
                        var colors=buffers.Cast<object>().Select(b=>Get(b,"Colors")).ToArray();
                        var indices=buffers.Cast<object>().Select(b=>Get(b,"Indices")).ToArray();
                        view.Refresh(pet);
                        for(int i=0;i<buffers.Count;i++)
                            Check(ReferenceEquals(vertices[i],Get(buffers[i],"Vertices")) && ReferenceEquals(colors[i],Get(buffers[i],"Colors")) && ReferenceEquals(indices[i],Get(buffers[i],"Indices")),"Stable mesh recreated managed buffers");
                        var triangle=pet.OrderedSprites.First(s=>s.GetType().Name=="TriangleMesh");
                        var uv=(Vector2[])Get(triangle,"UVvertices"); var oldUv=uv[0]; uv[0]=new Vector2(.123f,.456f);
                        var topology=(Array)Get(triangle,"triangles"); var tri=topology.GetValue(0); var a=Get(tri,"a"); var b=Get(tri,"b");
                        Set(tri,"a",b); Set(tri,"b",a); topology.SetValue(tri,0);
                        float alpha=(float)Get(triangle,"alpha"); Set(triangle,"alpha",.37f);
                        var sourceColors=(Color[])Get(triangle,"verticeColors"); var originalColors=sourceColors==null?null:(Color[])sourceColors.Clone();
                        view.Refresh(pet); Validate(view,pet); view.Refresh(pet); Validate(view,pet);
                        if(sourceColors!=null) Check(sourceColors.SequenceEqual(originalColors),"Refresh multiplied source custom-color alpha");
                        uv[0]=oldUv; Set(tri,"a",a); Set(tri,"b",b); topology.SetValue(tri,0); Set(triangle,"alpha",alpha);
                        Set(triangle,"isVisible",false); view.Refresh(pet); Validate(view,pet);
                        Set(triangle,"isVisible",true); view.Refresh(pet); Validate(view,pet);
                        var children=(IList)Get(pet.Container,"_childNodes"); var first=children[0]; var last=children[children.Count-1];
                        children[0]=last; children[children.Count-1]=first;
                        view.Refresh(pet); Validate(view,pet);
                        children[0]=first; children[children.Count-1]=last;
                    }
                }
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
            Debug.Log("SPRITE_MESH_BUFFER_DYNAMIC_CHECKS_PASSED");
        }
        static void Validate(SpriteMeshView view,ReferenceBridge pet)
        {
            var sprites=pet.OrderedSprites.ToArray(); var meshes=(List<Mesh>)Get(view,"meshes"); var objects=(List<GameObject>)Get(view,"objects");
            for(int i=0;i<objects.Count;i++)
            {
                bool visible=i<sprites.Length && (bool)Get(sprites[i],"isVisible"); Check(objects[i].activeSelf==visible,"Sprite visibility or count changed");
                if(!visible) continue;
                var sprite=sprites[i]; bool triangle=sprite.GetType().Name=="TriangleMesh";
                var points=(Vector2[])Get(sprite,triangle?"vertices":"_localVertices");
                Check(meshes[i].vertices.SequenceEqual(points.Select(p=>new Vector3(p.x,p.y,0))),"Dynamic vertex upload changed");
                var uv=triangle?(Vector2[])Get(sprite,"UVvertices"):new[]{Vector2.up,Vector2.one,Vector2.right,Vector2.zero};
                Check(meshes[i].uv.SequenceEqual(uv),"UV changes were cached away");
                var color=(Color)Get(sprite,"color"); float alpha=(float)Get(sprite,"alpha");
                var expected=triangle && (bool)Get(sprite,"customColor")?((Color[])Get(sprite,"verticeColors")).ToArray():Enumerable.Repeat(color,points.Length).ToArray();
                for(int c=0;c<expected.Length;c++) expected[c].a*=alpha;
                Check(meshes[i].colors.SequenceEqual(expected),"Dynamic sprite color or alpha changed");
                var indices=new List<int>();
                if(triangle) foreach(var tri in (Array)Get(sprite,"triangles")) foreach(string field in new[]{"a","b","c"}) indices.Add(Convert.ToInt32(Get(tri,field)));
                else indices.AddRange(new[]{0,1,2,0,2,3});
                Check(meshes[i].triangles.SequenceEqual(indices),"In-place topology/order change was ignored");
                Check(objects[i].GetComponent<MeshRenderer>().sortingOrder==i*2,"Sprite ordering changed");
                Check(objects[i].transform.localPosition==new Vector3((float)Get(sprite,"x"),(float)Get(sprite,"y"),0),"Sprite position changed");
            }
        }
    }
}
