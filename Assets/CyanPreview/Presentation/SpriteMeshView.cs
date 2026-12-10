using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace CyanPreview
{
    public sealed class SpriteMeshView : IDisposable
    {
        readonly Transform root;
        readonly List<Mesh> meshes = new List<Mesh>();
        readonly List<GameObject> objects = new List<GameObject>();
        readonly List<MeshRenderer> renderers = new List<MeshRenderer>();
        readonly List<SpriteBuffers> buffers = new List<SpriteBuffers>();
        readonly List<object> orderedSprites = new List<object>();
        static readonly Vector2[] QuadUv = { Vector2.up, Vector2.one, Vector2.right, Vector2.zero };
        static readonly int[] QuadIndices = { 0, 1, 2, 0, 2, 3 };
        sealed class SpriteBuffers
        {
            public Vector3[] Vertices = new Vector3[0];
            public Color[] Colors = new Color[0];
            public int[] Indices = new int[0];
            public bool SetIndex(int index, int value)
            {
                if (Indices[index] == value) return false;
                Indices[index] = value; return true;
            }
        }
        readonly Dictionary<Texture2D, Material> materials = new Dictionary<Texture2D, Material>();
        readonly GameObject headGlow;
        readonly Mesh glowMesh;
        readonly Material glowMaterial;
        public SpriteMeshView(Transform parent, int sortingOrder = 0)
        {
            root = new GameObject("Reference lizard").transform;
            root.SetParent(parent, false);
            root.gameObject.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = sortingOrder;
            headGlow = new GameObject("Head light");
            headGlow.transform.SetParent(root, false);
            glowMesh = new Mesh { vertices = new[] {
                new Vector3(-1, -1), new Vector3(1, -1), new Vector3(1, 1), new Vector3(-1, 1) },
                uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up },
                triangles = new[] { 0, 1, 2, 0, 2, 3 } };
            headGlow.AddComponent<MeshFilter>().sharedMesh = glowMesh;
            glowMaterial = new Material(Shader.Find("CyanPreview/HeadGlow"));
            var glowRenderer = headGlow.AddComponent<MeshRenderer>();
            glowRenderer.sharedMaterial = glowMaterial;
            glowRenderer.sortingOrder = -1;
            headGlow.SetActive(false);
        }
        public bool DesktopTransparency
        {
            set { glowMaterial.SetInt("_DstBlend", value ? 10 : 1); }
        }
        public bool Visible { set => root.gameObject.SetActive(value); }
        public bool HeadGlowEnabled { get; set; } = true;
        public void SetScale(float scale) => root.localScale = Vector3.one * scale;

        public void HoldFood(FoodMorselView food,ReferenceBridge reference)
        {
            var sprites=reference.OrderedSprites.ToArray();
            var heads=(Array)ReferenceContext.Get(reference.Leaser,"sprites");
            int start=(int)ReferenceContext.Get(reference.Graphics,"SpriteHeadStart");
            var upper=heads.GetValue(start+2); var head=heads.GetValue(start+3);
            float angle=(float)ReferenceContext.Get(head,"rotation")*Mathf.Deg2Rad;
            var direction=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
            var position=new Vector2((float)ReferenceContext.Get(head,"x"),(float)ReferenceContext.Get(head,"y"));
            float size=Mathf.Abs((float)ReferenceContext.Get(head,"scaleY"));
            food.Hold(root,position+direction*12*size,90-angle*Mathf.Rad2Deg,Array.IndexOf(sprites,upper)*2-1);
        }
        public void Refresh(ReferenceBridge reference)
        {
            // shortcut: local light spill only; match room lighting once a desktop surface model exists.
            headGlow.SetActive(HeadGlowEnabled && reference.Species.HeadLightRadius > 0);
            headGlow.transform.localPosition = reference.HeadPosition;
            headGlow.transform.localScale = Vector3.one * reference.Species.HeadLightRadius;
            var lightColor = reference.EffectColor;
            lightColor.a = .6f;
            glowMaterial.SetColor("_Tint", lightColor);
            orderedSprites.Clear();
            foreach (var sprite in reference.OrderedSprites) orderedSprites.Add(sprite);
            var sprites = orderedSprites;
            while (objects.Count < sprites.Count)
            {
                var go = new GameObject("Reference sprite " + objects.Count);
                go.transform.SetParent(root, false);
                var mesh = new Mesh();
                mesh.MarkDynamic();
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                renderers.Add(go.AddComponent<MeshRenderer>());
                buffers.Add(new SpriteBuffers());
                objects.Add(go);
                meshes.Add(mesh);
            }
            for (int i = 0; i < objects.Count; i++)
            {
                var go = objects[i];
                if (i >= sprites.Count) { go.SetActive(false); continue; }
                var sprite = sprites[i];
                go.SetActive((bool)ReferenceContext.Get(sprite, "isVisible"));
                if (!go.activeSelf) continue;
                var element = ReferenceContext.Get(sprite, "element");
                string name = (string)ReferenceContext.Get(element, "name");
                var texture = reference.Textures[name];
                if (!materials.TryGetValue(texture, out var material))
                {
                    material = new Material(Shader.Find("CyanPreview/Sprite"));
                    material.mainTexture = texture;
                    materials.Add(texture, material);
                }
                var renderer = renderers[i];
                renderer.sharedMaterial = material;
                renderer.sortingOrder = i*2;
                Vector2[] points;
                Vector2[] uv;
                Color[] customColors = null;
                var buffer = buffers[i];
                bool topologyChanged = false;
                Color color = (Color)ReferenceContext.Get(sprite, "color");
                float alpha = (float)ReferenceContext.Get(sprite, "alpha");
                if (sprite.GetType().Name == "TriangleMesh")
                {
                    points = (Vector2[])ReferenceContext.Get(sprite, "vertices");
                    uv = (Vector2[])ReferenceContext.Get(sprite, "UVvertices");
                    var triangles = (Array)ReferenceContext.Get(sprite, "triangles");
                    if (buffer.Indices.Length != triangles.Length * 3)
                    { buffer.Indices = new int[triangles.Length * 3]; topologyChanged = true; }
                    // The game can edit a triangle array in place: compare contents, not its identity.
                    for (int t = 0; t < triangles.Length; t++)
                    {
                        var triangle = triangles.GetValue(t);
                        topologyChanged |= buffer.SetIndex(t * 3, Convert.ToInt32(ReferenceContext.Get(triangle, "a")));
                        topologyChanged |= buffer.SetIndex(t * 3 + 1, Convert.ToInt32(ReferenceContext.Get(triangle, "b")));
                        topologyChanged |= buffer.SetIndex(t * 3 + 2, Convert.ToInt32(ReferenceContext.Get(triangle, "c")));
                    }
                    if ((bool)ReferenceContext.Get(sprite, "customColor"))
                        customColors = (Color[])ReferenceContext.Get(sprite, "verticeColors");
                }
                else
                {
                    ReferenceContext.Call(sprite, "UpdateLocalVertices");
                    points = (Vector2[])ReferenceContext.Get(sprite, "_localVertices");
                    uv = QuadUv;
                    if (buffer.Indices.Length != QuadIndices.Length)
                    { buffer.Indices = new int[QuadIndices.Length]; topologyChanged = true; }
                    for (int t = 0; t < QuadIndices.Length; t++) topologyChanged |= buffer.SetIndex(t, QuadIndices[t]);
                }
                var mesh = meshes[i];
                if (buffer.Vertices.Length != points.Length)
                {
                    buffer.Vertices = new Vector3[points.Length]; buffer.Colors = new Color[points.Length];
                    // Clear stale indices before a smaller cosmetic mesh replaces this slot.
                    mesh.Clear(); topologyChanged = true;
                }
                for (int v = 0; v < points.Length; v++)
                {
                    buffer.Vertices[v] = new Vector3(points[v].x, points[v].y, 0);
                    var current = customColors == null ? color : customColors[v];
                    current.a *= alpha; buffer.Colors[v] = current;
                }
                mesh.vertices = buffer.Vertices;
                mesh.uv = uv; // UVs and colors remain dynamic even when topology is unchanged.
                mesh.colors = buffer.Colors;
                if (topologyChanged) mesh.triangles = buffer.Indices;
                mesh.RecalculateBounds();
                go.transform.localPosition = new Vector3((float)ReferenceContext.Get(sprite, "x"), (float)ReferenceContext.Get(sprite, "y"), 0);
                go.transform.localRotation = Quaternion.Euler(0, 0, -(float)ReferenceContext.Get(sprite, "rotation"));
                go.transform.localScale = new Vector3((float)ReferenceContext.Get(sprite, "scaleX"), (float)ReferenceContext.Get(sprite, "scaleY"), 1);
            }
        }
        public Bounds VisibleBounds()
        {
            var bounds=new Bounds(root.position,Vector3.zero);
            bool found=false;
            for(int i=0;i<objects.Count;i++)
            {
                var go=objects[i];
                if(!go.activeSelf) continue;
                // Rain World parks hidden sprites at x=-10000 instead of disabling them.
                if(go.transform.localPosition.x<=-9999) continue;
                var current=renderers[i].bounds;
                if(!found) { bounds=current; found=true; } else bounds.Encapsulate(current);
            }
            return bounds;
        }
        public void Dispose()
        {
            foreach (var mesh in meshes) ReferenceContext.Release(mesh);
            foreach (var material in materials.Values) ReferenceContext.Release(material);
            ReferenceContext.Release(glowMaterial);
            ReferenceContext.Release(glowMesh);
            ReferenceContext.Release(root.gameObject);
        }
    }
}
