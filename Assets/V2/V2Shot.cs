using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace V2
{
    // 通用截图与一次性诊断：-shotv2 <路径> <秒数>
    public sealed class V2Shot : MonoBehaviour
    {
        static string path;
        static float at = 5f;
        float time;
        bool done;
        bool logged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Boot()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "-shotv2")
                {
                    path = args[i + 1];
                    if (i + 2 < args.Length)
                    {
                        float.TryParse(args[i + 2], out at);
                    }
                }
            }

            if (path == null)
            {
                return;
            }

            var go = new GameObject("V2Shot");
            DontDestroyOnLoad(go);
            go.AddComponent<V2Shot>();
        }

        void Update()
        {
            time += Time.unscaledDeltaTime;

            if (!logged && time >= at - .25f)
            {
                logged = true;
                var cam = Camera.main;
                int sprites = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>().Length;
                int canvases = UnityEngine.Object.FindObjectsOfType<Canvas>().Length;
                Debug.Log("V2DUMP scene=" + SceneManager.GetActiveScene().name +
                          " sprites=" + sprites + " canvases=" + canvases +
                          " cam=" + (cam ? cam.orthographicSize.ToString("F2") : "none") +
                          " aspect=" + (cam ? cam.aspect.ToString("F2") : "0"));
            }

            if (!done && time >= at)
            {
                done = true;
                ScreenCapture.CaptureScreenshot(path);
            }

            if (time > at + 1f)
            {
                Application.Quit();
            }
        }
    }
}
