using System.Threading.Tasks;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Arithmetic over a grid, shared out over the processor's cores by strips of rows. The work on one row must not read or write another row's result, so
    /// that the
    /// outcome does not depend on how many cores there are or who finishes first (the import log's IDUKKI_FINGERPRINT proves it). Only arithmetic: nothing of
    /// Unity's scenes, assets or meshes may be touched inside (Mathf, its noise included, is safe).
    /// </summary>
    public static class Strips
    {
        public static void Rows(int count, System.Action<int> row) => Parallel.For(0, count, row);

        /// <summary>For work that goes through one list for every strip: a few broad strips, first row and the row after the last.</summary>
        public static void Bands(int count, System.Action<int, int> band)
        {
            int many = System.Math.Min(count, System.Environment.ProcessorCount * 4);
            if (many <= 1)
            {
                band(0, count);
                return;
            }
            Parallel.For(0, many, b => band((int)((long)count * b / many), (int)((long)count * (b + 1) / many)));
        }
    }
}
