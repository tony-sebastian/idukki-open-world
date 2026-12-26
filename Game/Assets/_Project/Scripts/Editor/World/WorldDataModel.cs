using System;

namespace Idukki.Editor.World
{
    // Mirrors WorldData/<region>/world.json written by Tools/geo/build_world_data.py. Keep the two in sync.
    [Serializable] public class WorldData { public string region; public int res; public float sizeX, sizeZ, minHeight, maxHeight; public string[] sources; public Way[] roads, waterways; public Building[] buildings; public Place[] places; }
    [Serializable] public class Way { public long id; public string name, cls, surface; public float width; public bool bridge; public float[] pts; }
    [Serializable] public class Building { public long id; public string name, kind; public int levels; public float[] pts; }
    [Serializable] public class Place { public long id; public string name, kind; public float x, z; }
}
