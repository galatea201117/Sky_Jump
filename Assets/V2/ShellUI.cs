using System;
using SkyJump;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace V2
{
    // 外壳：标题 → 模式选择 → 角色选择。底图用像素背景，文字与按钮由 UI 绘制，保证清晰可改。
    public sealed class ShellUI : MonoBehaviour
    {
        static readonly Color Cream = new Color(.94f, .89f, .77f);
        static readonly Color Border = new Color(.36f, .28f, .19f);
        static readonly Color Shadow = new Color(.62f, .50f, .36f);
        static readonly Color Brown = new Color(.24f, .17f, .11f);
        static readonly Color Teal = new Color(.18f, .43f, .40f);
        static readonly Color TealDark = new Color(.10f, .28f, .26f);

        Canvas canvas;
        GameObject[] stages;
        GameObject help;
        int stage;
        bool girl;
        string shotPath;
        float shotTime;
        bool shotDone;
        bool autoStarted;
        Image foxFrame;
        Image girlFrame;

        void Awake()
        {
            Build();
            StartMenuMusic();
            ParseArgs();
            if (stage == 0 && V2Session.StartStage > 0)
            {
                stage = Mathf.Clamp(V2Session.StartStage, 1, 2);
            }

            V2Session.StartStage = 0;
            ShowStage(stage);
        }

        // 外壳场景本身没有音频：先用现成的主题曲循环作为标题页/模式选择的背景音乐。
        void StartMenuMusic()
        {
            // Shell 场景只有相机、没有 AudioListener，场景里没有监听器时 AudioSource 不会出声，这里补上。
            if (FindObjectOfType<AudioListener>() == null)
            {
                var cam = Camera.main != null ? Camera.main : FindObjectOfType<Camera>();
                if (cam != null)
                {
                    cam.gameObject.AddComponent<AudioListener>();
                }
                else
                {
                    gameObject.AddComponent<AudioListener>();
                }
            }

            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.volume = .32f;
            var clip = Resources.Load<AudioClip>("PostTheme");
            if (clip != null)
            {
                source.clip = clip;
                source.Play();
            }
        }

        void ParseArgs()
        {
            var args = Environment.GetCommandLineArgs();
            int wanted = -1;
            bool autoStory = false;
            bool autoClimb = false;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "-shotshell")
                {
                    if (i + 1 < args.Length)
                    {
                        shotPath = args[i + 1];
                    }

                    if (i + 2 < args.Length && int.TryParse(args[i + 2], out int s))
                    {
                        wanted = s;
                    }
                }
                else if (args[i] == "-autostory")
                {
                    autoStory = true;
                }
                else if (args[i] == "-autoclmb")
                {
                    autoClimb = true;
                }
            }

            if (wanted >= 0)
            {
                stage = Mathf.Clamp(wanted, 0, 2);
            }

            if (shotPath != null)
            {
                Screen.SetResolution(1280, 720, false);
            }

            if (autoStory)
            {
                autoStarted = true;
                V2Session.StoryMode = true;
                V2Session.AutoStart = false;
                SceneManager.LoadScene("SampleScene");
            }
            else if (autoClimb)
            {
                autoStarted = true;
                V2Session.IsGirl = false;
                V2Session.StoryMode = false;
                V2Session.AutoStart = true;
                SceneManager.LoadScene("Climb");
            }
        }

        void Update()
        {
            if (shotPath != null)
            {
                shotTime += Time.deltaTime;
                if (!shotDone && shotTime >= 1.2f)
                {
                    shotDone = true;
                    ScreenCapture.CaptureScreenshot(shotPath);
                }

                if (shotTime > 2.0f)
                {
                    Application.Quit();
                }

                return;
            }

            if (autoStarted)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (help != null && help.activeSelf)
                {
                    help.SetActive(false);
                    return;
                }

                if (stage == 0)
                {
                    Application.Quit();
                }
                else
                {
                    ShowStage(stage - 1);
                }

                return;
            }

            if (help != null && help.activeSelf && Input.GetKeyDown(KeyCode.Space))
            {
                help.SetActive(false);
                return;
            }

            if (stage == 0 && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            {
                ShowStage(1);
            }
        }

        void ShowStage(int next)
        {
            stage = Mathf.Clamp(next, 0, 2);
            for (int i = 0; i < stages.Length; i++)
            {
                if (stages[i] != null)
                {
                    stages[i].SetActive(i == stage);
                }
            }
        }

        void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280, 720);
            scaler.matchWidthOrHeight = 1f;

            stages = new[] { BuildTitle(), BuildMode(), BuildCharacter() };
            BuildHelp();
            SetCharacter(girl);
        }

        GameObject Bg(Transform parent, Color tint, bool dim)
        {
            var go = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>("MenuBg");
            img.color = tint;
            img.raycastTarget = false;

            if (dim)
            {
                var shade = new GameObject("Dim", typeof(RectTransform), typeof(Image));
                shade.transform.SetParent(go.transform, false);
                var srt = (RectTransform)shade.transform;
                srt.anchorMin = Vector2.zero;
                srt.anchorMax = Vector2.one;
                srt.offsetMin = Vector2.zero;
                srt.offsetMax = Vector2.zero;
                shade.GetComponent<Image>().color = new Color(.06f, .09f, .12f, .30f);
                shade.GetComponent<Image>().raycastTarget = false;
            }

            return go;
        }

        GameObject BuildTitle()
        {
            var root = Bg(canvas.transform, Color.white, false);
            root.name = "Title";
            var title = Label(root.transform, "Sky Jump", 96, Cream, 0f, 196f, 1000f, 120f, true);
            Outline(title.gameObject, Border, 4f);
            Label(root.transform, "云端拾遗 · 第二版", 28, Cream, 0f, 96f, 900f, 40f);

            Btn(root.transform, "开始游戏", 0f, 6f, 420f, 92f, Cream, Brown, () => ShowStage(1));
            Btn(root.transform, "游戏说明", 0f, -102f, 420f, 92f, Cream, Brown, ToggleHelp);
            Label(root.transform, "Esc 退出", 20, Cream, 0f, -262f, 400f, 30f);
            return root;
        }

        GameObject BuildMode()
        {
            var root = Bg(canvas.transform, Color.white, true);
            root.name = "Mode";
            var t = Label(root.transform, "选择模式", 64, Cream, 0f, 232f, 1000f, 90f, true);
            Outline(t.gameObject, Border, 4f);

            ModeCard(root.transform, "剧情模式", "三章 · 送信 · 到云顶", "FoxIdle", -238f, 18f, () =>
            {
                V2Session.StoryMode = true;
                V2Session.AutoStart = false;
                SceneManager.LoadScene("SampleScene");
            });

            ModeCard(root.transform, "无尽模式", "云梯 · 无限向上", "Feather", 238f, 18f, () => ShowStage(2));
            Btn(root.transform, "出发", 0f, -196f, 320f, 84f, Teal, Cream, () => ShowStage(2));
            Label(root.transform, "Esc 返回", 20, Cream, 0f, -286f, 400f, 30f);
            return root;
        }

        GameObject BuildCharacter()
        {
            var root = Bg(canvas.transform, new Color(.62f, .70f, .74f, 1f), true);
            root.name = "Character";
            var t = Label(root.transform, "选择旅伴", 60, Cream, 0f, 240f, 900f, 90f, true);
            Outline(t.gameObject, Border, 4f);
            Label(root.transform, "小狐狸 / 小女孩 · 能力相同", 22, Cream, 0f, 182f, 900f, 34f);

            foxFrame = Card(root.transform, "小狐狸", "FoxIdle", -178f, 16f, () => SetCharacter(false));
            girlFrame = Card(root.transform, "小女孩", "GirlIdle", 178f, 16f, () => SetCharacter(true));

            Btn(root.transform, "出发", 0f, -178f, 300f, 80f, Teal, Cream, StartGame);
            Label(root.transform, "Esc 返回", 20, Cream, 0f, -268f, 400f, 30f);
            return root;
        }

        void BuildHelp()
        {
            help = new GameObject("Help", typeof(RectTransform), typeof(Image));
            help.transform.SetParent(canvas.transform, false);
            var rt = (RectTransform)help.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            help.GetComponent<Image>().color = new Color(.05f, .07f, .09f, .86f);
            help.transform.SetAsLastSibling();

            Label(help.transform, "操作说明", 48, Cream, 0f, 236f, 900f, 70f, true);
            string[] lines =
            {
                "A / D 或 ← / →   左右移动",
                "↑ 或 空格   剧情模式跳跃",
                "J   剧情模式手记（暂停）",
                "Esc   暂停 / 返回",
                "无尽模式自动弹跳，只需左右修正落点",
                "点击 剧情 / 无尽 选择模式，出发前选旅伴",
            };
            for (int i = 0; i < lines.Length; i++)
            {
                Label(help.transform, lines[i], 24, Cream, 0f, 146f - i * 46f, 1000f, 34f);
            }

            Label(help.transform, "按 空格 或 Esc 关闭", 20, new Color(.78f, .82f, .78f), 0f, -220f, 800f, 30f);
            help.SetActive(false);
        }

        void ToggleHelp()
        {
            if (help != null)
            {
                help.SetActive(!help.activeSelf);
            }
        }

        void SetCharacter(bool isGirl)
        {
            girl = isGirl;
            V2Session.IsGirl = girl;
            if (foxFrame != null)
            {
                foxFrame.color = girl ? new Color(1f, 1f, 1f, .55f) : Color.white;
            }

            if (girlFrame != null)
            {
                girlFrame.color = girl ? Color.white : new Color(1f, 1f, 1f, .55f);
            }
        }

        void StartGame()
        {
            V2Session.IsGirl = girl;
            V2Session.StoryMode = false;
            V2Session.AutoStart = true;
            SceneManager.LoadScene("Climb");
        }

        Image ModeCard(Transform parent, string name, string sub, string icon, float x, float y, Action onClick)
        {
            var frame = Panel(parent, name, Border, x, y, 400f, 280f);
            frame.GetComponent<Image>().raycastTarget = true;
            var inner = Panel(frame.transform, "Inner", Cream, 0f, 0f, 400f - 10f, 280f - 10f);
            var iconRt = Panel(inner.transform, "Icon", Color.white, 0f, 76f, 88f, 88f);
            var img = iconRt.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>(icon);
            img.preserveAspect = true;
            img.raycastTarget = false;

            Label(inner.transform, name, 34, Brown, 0f, -14f, 340f, 46f, true);
            Label(inner.transform, sub, 19, new Color(.35f, .28f, .20f), 0f, -56f, 340f, 28f);

            var btn = frame.gameObject.AddComponent<Button>();
            btn.targetGraphic = frame.GetComponent<Image>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick());
            return frame.GetComponent<Image>();
        }

        Image Card(Transform parent, string name, string spriteName, float x, float y, Action onClick)
        {
            var frame = Panel(parent, name, Border, x, y, 280f, 300f);
            frame.GetComponent<Image>().raycastTarget = true;
            var inner = Panel(frame.transform, "Inner", Cream, 0f, 0f, 270f, 290f);
            var iconRt = Panel(inner.transform, "Icon", Color.white, 0f, 30f, 104f, 104f);
            var img = iconRt.GetComponent<Image>();
            img.sprite = Resources.Load<Sprite>(spriteName);
            img.preserveAspect = true;
            img.raycastTarget = false;
            Label(inner.transform, name, 26, Brown, 0f, -96f, 240f, 40f, true);

            var btn = frame.gameObject.AddComponent<Button>();
            btn.targetGraphic = frame.GetComponent<Image>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick());
            return frame.GetComponent<Image>();
        }

        RectTransform Panel(Transform parent, string name, Color color, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return rt;
        }

        void Btn(Transform parent, string text, float x, float y, float w, float h, Color bg, Color fg, Action onClick)
        {
            var frame = Panel(parent, text, Border, x, y, w, h);
            frame.GetComponent<Image>().raycastTarget = true;
            var inner = Panel(frame.transform, "Inner", bg, 0f, 0f, w - 8f, h - 8f);
            Label(inner.transform, text, 34, fg, 0f, 0f, w - 30f, h, true);

            var btn = frame.gameObject.AddComponent<Button>();
            btn.targetGraphic = frame.GetComponent<Image>();
            btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => onClick());
        }

        static void Outline(GameObject go, Color color, float distance)
        {
            var outline = go.AddComponent<Outline>();
            outline.effectColor = color;
            outline.effectDistance = new Vector2(distance, -distance);
        }

        Text Label(Transform parent, string text, int size, Color color, float x, float y, float w, float h, bool bold = false)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(.5f, .5f);
            rt.anchoredPosition = new Vector2(x, y);
            rt.sizeDelta = new Vector2(w, h);
            var t = go.GetComponent<Text>();
            t.font = UiFont();
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.color = color;
            t.alignment = TextAnchor.MiddleCenter;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        static Font font;

        static Font UiFont()
        {
            if (font == null)
            {
                font = Font.CreateDynamicFontFromOSFont(
                    new[] { "Microsoft YaHei", "PingFang SC", "Noto Sans CJK SC", "SimHei", "SimSun" }, 32);
            }

            return font;
        }
    }
}
