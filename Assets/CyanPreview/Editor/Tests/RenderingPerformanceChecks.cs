using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using static CyanPreview.ReferenceContext;

namespace CyanPreview.Editor
{
    // Deliberately measures the two optimization targets, not an entire live desktop frame.
    public static class RenderingPerformanceChecks
    {
        static long Allocated() => UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong();
        public static void Verify()
        {
            using(var context=new ReferenceContext(Path.GetFullPath("local-data"))) SpriteMeshBufferChecks.Run(context);
            SharedWindowSnapshotChecks.Run();
        }
        public static void Benchmark()
        {
            string label=Environment.GetEnvironmentVariable("LIZOR_BENCHMARK_LABEL") ?? "current";
            string output=Path.GetFullPath("Logs/performance/"+label); Directory.CreateDirectory(output);
            var report=new StringBuilder("scenario,operation,repeat,msPerFrame,heapDeltaBytesPerFrame,gc0\n");
            using(var context=new ReferenceContext(Path.GetFullPath("local-data")))
            using(var native=new WindowsDesktop(Process.GetCurrentProcess().Id))
            foreach(int count in new[]{1,2,3}) foreach(bool separated in new[]{false,true}) foreach(bool fighting in new[]{false,true})
            {
                string scenario=count+"pet_"+(separated?"far":"near")+"_"+(fighting?"fight":"idle");
                var root=new GameObject("Performance fixture"); root.SetActive(false);
                var host=root.AddComponent<DesktopApp>();
                var pets=(List<DesktopPet>)Get(host,"pets");
                Set(host,"native",native); Set(host,"settings",new DesktopSettings {allowFighting=fighting});
                try
                {
                    string[] species={"cyan","white","blue"};
                    for(int p=0;p<count;p++)
                    {
                        var pet=new DesktopPet(context,root.transform,new DesktopPetConfiguration {key=species[p],species=species[p],id=(9320+p).ToString(),scale=1.5f,roam=false,sound=false},new Rect(-900,-450,1800,900),p);
                        pets.Add(pet);
                        for(int t=0;t<80;t++) pet.Advance(.025f,false,false);
                        pet.Motion.ShiftWithSurface(new Vector2((p-(count-1)*.5f)*(separated?550:80),0)-pet.Motion.Position);
                    }
                    if(fighting && count>1)
                    {
                        var fight=new PetScuffle(); fight.TryStartManual();
                        ((Dictionary<string,PetScuffle>)Get(host,"scuffles")).Add("cyan|white",fight);
                    }
                    foreach(var pet in pets) for(int t=0;t<40;t++) pet.Advance(.025f,false,false);
                    Call(host,"AdvanceScuffles",.025f);
                    foreach(var pet in pets) pet.Draw();
                    Action mesh=()=> { foreach(var pet in pets) pet.View.Refresh(pet.Pet); };
                    Measure(report,scenario,"mesh",mesh);
                    Measure(report,scenario,"windows",()=>Call(host,"RefreshWindows"));
                    // Fixed geometry rendering verifies alpha, sorting, materials and the broad union rectangle.
                    root.SetActive(true);
                    Capture(pets,output,scenario);

                    File.WriteAllText(Path.Combine(output,scenario+".sha256"),Fingerprint(pets.Select(p=>(object)p.View)));
                    CompareBaseline(pets,output,scenario);
                    root.SetActive(false);
                }
                finally
                {
                    Call(host,"ClearGrapples"); foreach(var pet in pets) pet.Dispose(); pets.Clear();
                    Set(host,"native",null); UnityEngine.Object.DestroyImmediate(root);
                }
            }
            File.WriteAllText(Path.Combine(output,"measurements.csv"),report.ToString());
            UnityEngine.Debug.Log("RENDERING_BENCHMARK_PASSED "+output);
        }
        static void Measure(StringBuilder report,string scenario,string operation,Action action)
        {
            for(int i=0;i<100;i++) action();
            for(int repeat=0;repeat<3;repeat++)
            {
                GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect();
                int gc=GC.CollectionCount(0); long allocated=Allocated(); long start=Stopwatch.GetTimestamp();
                const int frames=300;
                for(int i=0;i<frames;i++) action();
                double ms=(Stopwatch.GetTimestamp()-start)*1000.0/Stopwatch.Frequency/frames;
                long bytes=(Allocated()-allocated)/frames;
                report.AppendFormat(CultureInfo.InvariantCulture,"{0},{1},{2},{3:F6},{4},{5}\n",scenario,operation,repeat,ms,bytes,GC.CollectionCount(0)-gc);
            }
        }
        static string Fingerprint(IEnumerable<object> views)
        {
            using(var stream=new MemoryStream()) using(var writer=new BinaryWriter(stream))
            {
                foreach(var view in views)
                {
                    var meshes=(List<Mesh>)Get(view,"meshes"); var objects=(List<GameObject>)Get(view,"objects");
                    for(int i=0;i<meshes.Count;i++)
                    {
                        var go=objects[i]; writer.Write(go.activeSelf); if(!go.activeSelf) continue;
                        foreach(var v in meshes[i].vertices) {writer.Write(v.x); writer.Write(v.y); writer.Write(v.z);}
                        foreach(var v in meshes[i].uv) {writer.Write(v.x);writer.Write(v.y);}
                        foreach(var v in meshes[i].colors) {writer.Write(v.r);writer.Write(v.g);writer.Write(v.b);writer.Write(v.a);}
                        foreach(var v in meshes[i].triangles) writer.Write(v);
                        var t=go.transform; writer.Write(t.localPosition.ToString("R")); writer.Write(t.localRotation.ToString("R")); writer.Write(t.localScale.ToString("R"));
                        var renderer=go.GetComponent<MeshRenderer>(); writer.Write(renderer.sortingOrder); writer.Write(renderer.sharedMaterial.mainTexture.name ?? "");
                    }
                }
                writer.Flush(); using(var sha=SHA256.Create()) return BitConverter.ToString(sha.ComputeHash(stream.ToArray())).Replace("-","");
            }
        }
        static void CompareBaseline(List<DesktopPet> pets,string output,string scenario)
        {
            var baseline=new List<BaselineSpriteMeshView>();
            try
            {
                for(int p=0;p<pets.Count;p++)
                {
                    var view=new BaselineSpriteMeshView(pets[p].Root.transform,p) {DesktopTransparency=true};
                    baseline.Add(view); view.Refresh(pets[p].Pet); pets[p].View.Visible=false;
                }
                if(Fingerprint(baseline.Cast<object>())!=Fingerprint(pets.Select(p=>(object)p.View)))
                    throw new Exception("Same-state baseline mesh mismatch: "+scenario);
                Capture(pets,output,scenario+"_legacy");
                if(!File.ReadAllBytes(Path.Combine(output,scenario+".png")).SequenceEqual(File.ReadAllBytes(Path.Combine(output,scenario+"_legacy.png"))))
                    throw new Exception("Same-state baseline pixels mismatch: "+scenario);
                UnityEngine.Debug.Log("SAME_STATE_BASELINE_MESH_PIXELS_PASSED "+scenario);
            }
            finally { foreach(var view in baseline) view.Dispose(); foreach(var pet in pets) pet.View.Visible=true; }
        }
        static void Capture(List<DesktopPet> pets,string output,string scenario)
        {
            var cameraObject=new GameObject("Performance capture"); var camera=cameraObject.AddComponent<Camera>();
            var target=new RenderTexture(1536,512,24,RenderTextureFormat.ARGB32); target.Create();
            var pixels=new Texture2D(1536,512,TextureFormat.RGBA32,false); var previous=RenderTexture.active;
            try
            {
                var bounds=pets[0].View.VisibleBounds(); foreach(var pet in pets) bounds.Encapsulate(pet.View.VisibleBounds());
                camera.orthographic=true; camera.orthographicSize=Mathf.Max(100,bounds.extents.y*1.1f,bounds.extents.x/3*1.1f);
                camera.transform.position=new Vector3(bounds.center.x,bounds.center.y,-10); camera.clearFlags=CameraClearFlags.SolidColor; camera.backgroundColor=Color.clear;
                camera.targetTexture=target; camera.Render(); RenderTexture.active=target;
                pixels.ReadPixels(new Rect(0,0,1536,512),0,0); pixels.Apply();
                File.WriteAllBytes(Path.Combine(output,scenario+".png"),pixels.EncodeToPNG());
            }
            finally {RenderTexture.active=previous; camera.targetTexture=null; UnityEngine.Object.DestroyImmediate(pixels); target.Release(); UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(cameraObject);}
        }
        public static void Windows()
        {
            string label=Environment.GetEnvironmentVariable("LIZOR_BENCHMARK_LABEL") ?? "current";
            PreviewBuild.CreateScene();
            var report=UnityEditor.BuildPipeline.BuildPlayer(new[]{"Assets/Scenes/Preview.unity"},"Builds/Performance-"+label+"/Lizor.exe",UnityEditor.BuildTarget.StandaloneWindows64,UnityEditor.BuildOptions.None);
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded) throw new Exception("Performance player build failed");
            UnityEngine.Debug.Log("PERFORMANCE_PLAYER_BUILD_PASSED "+label);
        }
    }
}
