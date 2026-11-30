// Gift Hunt - starts the game automatically when you press Play in any scene of this project.
using UnityEngine;

namespace GiftHunt
{
    public static class GHBoot
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (Object.FindFirstObjectByType<GHGame>() != null) return;
            new GameObject("Gift Hunt").AddComponent<GHGame>();
        }
    }
}
