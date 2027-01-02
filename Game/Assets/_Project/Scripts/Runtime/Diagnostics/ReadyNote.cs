using System.Collections;
using System.Globalization;
using Idukki.World;
using UnityEngine;

namespace Idukki.Diagnostics
{
    /// <summary>Writes one line to the log when the world has come up round the player: the machines that start every finished game wait for it
    /// (Tools/ci/try_game.sh).</summary>
    public sealed class ReadyNote : MonoBehaviour
    {
        const float Lasts = 3f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            new GameObject("Ready Note").AddComponent<ReadyNote>();
        }

        IEnumerator Start()
        {
            yield return new WaitUntil(() => WorldStreamer.Instance && WorldStreamer.Instance.Settled && !Core.GameState.Starting);
            yield return new WaitForSecondsRealtime(Lasts);
            Debug.Log(
                "IDUKKI_READY the world is there after " + Time.realtimeSinceStartup.ToString("0", CultureInfo.InvariantCulture) + " s"
            );
            Destroy(gameObject);
        }
    }
}
