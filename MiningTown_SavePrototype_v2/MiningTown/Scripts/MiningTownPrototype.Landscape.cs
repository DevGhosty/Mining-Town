using UnityEngine;

namespace MiningTown
{
    public sealed partial class MiningTownPrototype
    {
        private Texture2D pathMask;

        private void PaintPaths(params Material[] soils)
        {
            Bounds groundBounds = ground.GetComponent<MeshRenderer>().bounds;
            float left = groundBounds.min.x, south = groundBounds.min.z;
            Vector3 extent = groundBounds.size;
            int width = Mathf.Clamp(Mathf.CeilToInt(extent.x * 6),16,1024);
            int height = Mathf.Clamp(Mathf.CeilToInt(extent.z * 6),16,1024);
            float dx = extent.x / width, dz = extent.z / height;
            var pixels = new Color32[width*height];
            foreach (MeshRenderer road in roads)
            {
                if (road == null || !road.enabled || !road.gameObject.activeInHierarchy)
                {
                    continue;
                }
                Bounds box = road.bounds;
                if (box.max.y > groundBounds.max.y + .4f)
                {
                    continue;
                }
                Bounds local = road.localBounds;
                Vector3 size = road.transform.lossyScale;
                Matrix4x4 inverse = road.transform.worldToLocalMatrix;
                int x0 = Mathf.Max(0,Mathf.FloorToInt((box.min.x - left - 1) / dx));
                int x1 = Mathf.Min(width-1,Mathf.CeilToInt((box.max.x - left + 1) / dx));
                int z0 = Mathf.Max(0,Mathf.FloorToInt((box.min.z - south - 1) / dz));
                int z1 = Mathf.Min(height-1,Mathf.CeilToInt((box.max.z - south + 1) / dz));
                for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        Vector3 world = new Vector3(left+(x+.5f)*dx,box.center.y,south+(z+.5f)*dz);
                        Vector3 delta = inverse.MultiplyPoint3x4(world) - local.center;
                        float ex = (local.extents.x - Mathf.Abs(delta.x)) * Mathf.Abs(size.x);
                        float ez = (local.extents.z - Mathf.Abs(delta.z)) * Mathf.Abs(size.z);
                        float coverage = Mathf.Clamp01(.5f + Mathf.Min(ex,ez) / 1.65f);
                        byte value = (byte)Mathf.RoundToInt(coverage*255);
                        int index = z*width+x;
                        if (value > pixels[index].r)
                        {
                            pixels[index] = new Color32(value, 0, 0, 255);
                        }
                    }
                road.forceRenderingOff = true;
            }
            pathMask = new Texture2D(width,height,TextureFormat.RGBA32,false,true);
            pathMask.name = "Town paths";
            pathMask.wrapMode = TextureWrapMode.Clamp;
            pathMask.filterMode = FilterMode.Bilinear;
            pathMask.SetPixels32(pixels);
            pathMask.Apply(false,true);
            Texture2D dirt = Resources.Load<Texture2D>(TownArtAtlas.Folder + "Trail");
            foreach (Material surface in soils)
            {
                surface.SetTexture("_RoadMask",pathMask);
                surface.SetTexture("_TrailTex",dirt);
                surface.SetVector("_MapArea",new Vector4(left,south,1f/extent.x,1f/extent.z));
                surface.SetFloat("_PaintPaths",1f);
            }
        }

        private Material TerrainFinish(Shader shader, string textureName, float tileSize, Color tint,
            float unevenEdge = 0f, bool stream = false)
        {
            var material = new Material(shader);
            material.name = "Mining Town " + textureName;
            material.mainTexture = Resources.Load<Texture2D>(TownArtAtlas.Folder + textureName);
            material.SetColor("_Color", tint);
            material.SetFloat("_TileSize", tileSize);
            material.SetFloat("_EdgeWidth", unevenEdge);
            material.SetFloat("_Stream", stream ? 1f : 0f);
            materials.Add(material);
            return material;
        }

        private void DressSurfaces()
        {
            Shader surface = Resources.Load<Shader>(TownArtAtlas.Folder + "ValleySurface");
            if (surface == null || !surface.isSupported)
            {
                return;
            }
            Material meadow = TerrainFinish(surface, "Meadow", 9f, Color.white);
            Material path = TerrainFinish(surface, "Trail", 8f, Color.white, .37f);
            Material grove = TerrainFinish(surface, "Meadow", 7.5f, new Color(.81f,.86f,.83f), 1.6f);
            Material gravel = TerrainFinish(surface, "Ballast", 5.5f, Color.white, .9f);
            Material soil = TerrainFinish(surface, "Trail", 4.5f, new Color(.72f,.66f,.63f), .095f);
            Material wood = TerrainFinish(surface, "Boards", 3.3f, Color.white);
            Material water = TerrainFinish(surface, "Stream", 6.2f, Color.white, 0, true);
            ground.GetComponent<MeshRenderer>().sharedMaterial = meadow;
            river.GetComponent<MeshRenderer>().sharedMaterial = water;
            foreach (MeshRenderer road in roads)
            {
                if (road != null)
                {
                    road.sharedMaterial = path;
                }
            }

            PaintPaths(meadow,grove,gravel);

            Vector3 center = ground.position;
            float width = ground.lossyScale.x + 80;
            Shape("Distant meadow", PrimitiveType.Cube, new Vector3(center.x,-.34f,center.z),
                new Vector3(width,.14f,ground.lossyScale.z + 70),meadow);
            Shape("Distant stream", PrimitiveType.Cube, new Vector3(center.x,-.004f,river.position.z),
                new Vector3(width,.024f,river.lossyScale.z),water);

            foreach (MeshRenderer mesh in GetComponentsInChildren<MeshRenderer>(true))
            {
                Transform t = mesh.transform;
                Vector3 foot = new Vector3(t.position.x, .07f, t.position.z);
                switch (mesh.name)
                {
                    case "Water ripple": case "Vegetables": case "Bean leaves":
                        mesh.enabled = false;
                        if (mesh.name != "Water ripple")
                        {
                            Picture("Seedlings", t.parent, foot, mesh.name == "Vegetables" ? .49f : .79f);
                        }
                        break;
                    case "Western forest floor": mesh.sharedMaterial = grove; break;
                    case "Old freight yard": case "Ridge gravel": mesh.sharedMaterial = gravel; break;
                    case "Prepared soil": case "Garden bed": mesh.sharedMaterial = soil; break;
                    case "Floorboard": case "Side wall": case "Rail sleeper":
                        mesh.sharedMaterial = wood; break;
                    case "Old rail cart":
                        mesh.enabled = false;
                        Picture("OreCart", t.parent, foot, 1.42f); break;
                    case "Freight crate":
                        mesh.enabled = false;
                        Picture("Crates", t.parent, foot, 1.35f, 0, t.position.z < -6); break;
                    case "Trail work sign":
                        mesh.enabled = false;
                        Picture("Noticeboard", t.parent, foot, 1.38f); break;
                    case "Fallen timber":
                        mesh.enabled = false;
                        var logs = Picture("WoodBundle", t.parent, foot, 1.95f, .85f, t.position.z < 0);
                        logs.color = new Color(.73f,.72f,.64f); break;
                    case "Unpowered circuit panel":
                        mesh.enabled = false;
                        Picture("Switchbox", t.parent, foot, 1.18f); break;
                }
            }
        }
    }
}
