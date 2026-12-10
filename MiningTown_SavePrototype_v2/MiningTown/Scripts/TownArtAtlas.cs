using System;
using System.Collections.Generic;
using UnityEngine;

namespace MiningTown
{
    internal sealed class TownArtAtlas
    {
        internal const string Folder = "MiningTownArt/";
        private readonly Dictionary<string, Sprite> frames = new Dictionary<string, Sprite>();

        [Serializable]
        private sealed class Entry
        {
            public string name = "";
            public int x = 0, y = 0, width = 0, height = 0;
        }

        [Serializable]
        private sealed class Index { public Entry[] entries = null; }

        public static TownArtAtlas Load()
        {
            var atlas = new TownArtAtlas();
            if (atlas.AddSheet("Scenery", "SceneryIndex") && atlas.AddSheet("WorkshopProps", "WorkshopPropsIndex"))
            {
                return atlas;
            }
            atlas.Dispose();
            return null;
        }

        private bool AddSheet(string image, string metadata)
        {
            var texture = Resources.Load<Texture2D>(Folder + image);
            var file = Resources.Load<TextAsset>(Folder + metadata);
            if (texture == null || file == null)
            {
                return false;
            }
            var index = JsonUtility.FromJson<Index>(file.text);
            if (index == null || index.entries == null || index.entries.Length == 0)
            {
                return false;
            }
            foreach (Entry entry in index.entries)
            {
                var rect = new Rect(entry.x, entry.y, entry.width, entry.height);
                Sprite frame = Sprite.Create(texture, rect, new Vector2(.5f, 0f), 32f, 0, SpriteMeshType.FullRect);
                frame.name = entry.name;
                frames.Add(entry.name, frame);
            }
            return true;
        }

        public Sprite this[string name] { get { return frames[name]; } }

        public void Dispose()
        {
            foreach (Sprite sprite in frames.Values) UnityEngine.Object.Destroy(sprite);
            frames.Clear();
        }
    }
}
