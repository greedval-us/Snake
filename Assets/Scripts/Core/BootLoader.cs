using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SnakeWords
{
    public sealed class BootLoader : MonoBehaviour
    {
        IEnumerator Start()
        {
            RuntimeFramePacing.Apply();
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            yield return L10n.Initialize();
            SceneManager.LoadScene("MainMenu");
        }
    }
}
