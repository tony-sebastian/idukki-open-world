using Idukki.Planning;
using Idukki.World;
using UnityEngine;

namespace Idukki.Editor.World
{
    /// <summary>
    /// Houses the player can own: finds a level plot beside a road for each, and builds the house on it from the Blender model
    /// (Tools/blender/make_home.py), every one in colours of its own. The plot is the house, its veranda and its walled yard.
    /// </summary>
    public static partial class HomeFactory
    {
        const string Dir = "Assets/_Project/Art/Buildings/Home/";

        public static House Create(Site site, Transform parent) => new HomeWork(site, parent).Run();
    }
}
