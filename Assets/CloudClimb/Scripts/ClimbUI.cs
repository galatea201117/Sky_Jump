using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CloudClimb
{
    public sealed class ClimbUI : MonoBehaviour
    {
        static readonly Color Ink = new Color32(39, 63, 74, 255);
        static readonly Color Paper = new Color32(255, 246, 220, 255);
        static readonly Color Pine = new Color32(38, 103, 103, 255);
        static readonly Color Muted = new Color32(84, 103, 102, 255);
        static readonly Color Warm = new Color32(246, 216, 169, 255);

        ClimbGame game;
        Font font;
        Canvas canvas;
        GameObject hud;
        GameObject menu;
        GameObject over;
        GameObject paused;
        Text score;
        Text height;
        Text bestMenu;
        Button foxChoice;
        Button girlChoice;
        Text overScore;
        Text bestOver;
        Image damage;
        readonly Image[] hearts = new Image[3];

        public void Build(ClimbGame owner)
        {
            game = owner;
            font = Font.CreateDynamicFontFromOSFont(
                new[] { "Microsoft YaHei", "Microsoft YaHei UI", "PingFang SC", "Noto Sans CJK SC", "SimHei" }, 22);

            var canvasGo = new GameObject("UI", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.matchWidthOrHeight = 1f;

            if (FindObjectOfType<EventSystem>() == null)
            {
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            }

            BuildHud();
            BuildMenu();
            BuildOver();
            BuildPause();
        }

        void BuildHud()
        {
            hud = Fullscreen("HUD", 0f).gameObject;
            hud.GetComponent<Image>().raycastTarget = false;


            score = Label(hud.transform, "0", 30, Paper, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(28f, -18f), new Vector2(320f, 44f), true);
            height = Label(hud.transform, "0 m", 15, new Color(.82f, .88f, .86f), TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(30f, -64f), new Vector2(220f, 24f));

            var heartSprite = Resources.Load<Sprite>("Heart");
            for (int i = 0; i < hearts.Length; i++)
            {
                var rt = Node(hud.transform, "Heart", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
                    new Vector2(-28f - i * 34f, -18f), new Vector2(26f, 26f));
                hearts[i] = rt.gameObject.AddComponent<Image>();
                hearts[i].sprite = heartSprite;
                hearts[i].preserveAspect = true;
                hearts[i].raycastTarget = false;
            }

            var hint = Label(hud.transform, "A / D 移动 · 自动弹跳 · 别掉下去", 13, Paper, TextAnchor.MiddleCenter,
                new Vector2(.5f, 0f), new Vector2(.5f, 0f), new Vector2(0f, 20f), new Vector2(400f, 22f));
            Shadowed(score);
            Shadowed(height);
            Shadowed(hint);
        }

        void BuildMenu()
        {
            menu = Fullscreen("Menu", .74f).gameObject;
            Label(menu.transform, "云 梯", 58, Paper, TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 150f), new Vector2(600f, 78f), true);
            Label(menu.transform, "无限模式 · 越高越难，落点自己选", 18, Warm, TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 92f), new Vector2(600f, 28f));
            bestMenu = Label(menu.transform, "最高分 0", 16, Paper, TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 50f), new Vector2(400f, 26f));
            foxChoice = Btn(menu.transform, "小狐狸", new Vector2(-96f, -6f), new Vector2(170f, 92f), () =>
            {
                game.SetCharacter(false);
                ShowChoice();
            });
            Decorate(foxChoice, "FoxIdle");
            girlChoice = Btn(menu.transform, "小女孩", new Vector2(96f, -6f), new Vector2(170f, 92f), () =>
            {
                game.SetCharacter(true);
                ShowChoice();
            });
            Decorate(girlChoice, "GirlIdle");
            Btn(menu.transform, "开始攀爬", new Vector2(0f, -92f), new Vector2(240f, 52f), game.StartRun);
            Label(menu.transform, "空格 开始 · A / D 移动 · 点头像换角色", 13, new Color(.78f, .85f, .83f), TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, -138f), new Vector2(700f, 22f));
            Btn(menu.transform, "返回模式选择", new Vector2(0f, -186f), new Vector2(240f, 40f), game.ReturnToShell);
        }

        void BuildPause()
        {
            paused = Fullscreen("Paused", .78f).gameObject;
            Label(paused.transform, "暂停", 46, Paper, TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 110f), new Vector2(500f, 62f), true);
            Btn(paused.transform, "继续", new Vector2(0f, 16f), new Vector2(260f, 54f), game.Resume);
            Btn(paused.transform, "返回模式选择", new Vector2(0f, -56f), new Vector2(260f, 50f), game.ReturnToShell);
            Label(paused.transform, "Esc 返回模式选择 · 点继续恢复", 13, Muted, TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, -124f), new Vector2(520f, 22f));
        }

        void BuildOver()
        {
            over = Fullscreen("Over", .78f).gameObject;
            Label(over.transform, "掉下去了", 46, Paper, TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 120f), new Vector2(600f, 62f), true);
            overScore = Label(over.transform, "本局 0 分", 26, Warm, TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 56f), new Vector2(500f, 34f));
            bestOver = Label(over.transform, "最高 0", 16, Paper, TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, 16f), new Vector2(400f, 24f));
            Btn(over.transform, "再来一局", new Vector2(0f, -46f), new Vector2(260f, 50f), game.StartRun);
            Btn(over.transform, "返回主菜单", new Vector2(0f, -104f), new Vector2(260f, 46f),
                () => UnityEngine.SceneManagement.SceneManager.LoadScene("Shell"));
            Label(over.transform, "按 R 重来", 13, Muted, TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(0f, -154f), new Vector2(400f, 22f));
        }


        public void Show(Phase phase)
        {
            hud.SetActive(phase == Phase.Playing);
            menu.SetActive(phase == Phase.Menu);
            over.SetActive(phase == Phase.Over);
            paused.SetActive(phase == Phase.Paused);

            if (phase == Phase.Menu)
            {
                bestMenu.text = "最高分 " + game.Best;
                ShowChoice();
            }
            else if (phase == Phase.Over)
            {
                overScore.text = "本局 " + game.Score + " 分 · " + Mathf.FloorToInt(game.Height) + " m";
                bestOver.text = "最高 " + Mathf.Max(game.Best, game.Score);
            }


            UpdateHud();
        }

        static void Decorate(Button button, string spriteName)
        {
            var art = Node(button.transform, "Art", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f),
                new Vector2(0f, 18f), new Vector2(56f, 56f));
            var img = art.gameObject.AddComponent<Image>();
            img.sprite = Resources.Load<Sprite>(spriteName);
            img.preserveAspect = true;
            img.raycastTarget = false;

            var label = button.GetComponentInChildren<Text>();
            if (label != null)
            {
                label.fontSize = 16;
                label.rectTransform.anchoredPosition = new Vector2(0f, -30f);
            }
        }

        void ShowChoice()
        {
            if (foxChoice == null)
            {
                return;
            }

            foxChoice.GetComponent<Image>().color = game.IsGirl ? Muted : Pine;
            girlChoice.GetComponent<Image>().color = game.IsGirl ? Pine : Muted;
        }

        public void UpdateHud()
        {
            if (score == null)
            {
                return;
            }

            score.text = game.Score.ToString();
            height.text = Mathf.FloorToInt(game.Height) + " m";
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i].color = i < game.Lives ? Color.white : new Color(.32f, .34f, .36f, .55f);
            }
        }

        public void FlashDamage()
        {
            if (damage != null)
            {
                damage.color = new Color(1f, .3f, .28f, .26f);
            }
        }

        void Update()
        {
            if (damage != null && damage.color.a > 0f)
            {
                var c = damage.color;
                c.a = Mathf.MoveTowards(c.a, 0f, Time.deltaTime * 1.6f);
                damage.color = c;
            }
        }

        static void Shadowed(Text text)
        {
            var outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(.06f, .10f, .13f, .9f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
        }

        RectTransform Fullscreen(string name, float alpha)
        {
            var rt = Node(canvas.transform, name, Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            var img = rt.gameObject.AddComponent<Image>();
            img.color = new Color(.07f, .12f, .16f, alpha);
            img.raycastTarget = alpha > 0f;

            if (name == "HUD" && damage == null)
            {
                var d = Node(rt, "Damage", Vector2.zero, Vector2.one, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
                d.offsetMin = Vector2.zero;
                d.offsetMax = Vector2.zero;
                damage = d.gameObject.AddComponent<Image>();
                damage.color = new Color(1f, .3f, .28f, 0f);
                damage.raycastTarget = false;
            }

            return rt;
        }

        static RectTransform Node(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
            return rt;
        }

        Text Label(Transform parent, string text, int size, Color color, TextAnchor align, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 box, bool bold = false)
        {
            var rt = Node(parent, "Label", anchor, anchor, pivot, pos, box);
            var t = rt.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.text = text;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        Button Btn(Transform parent, string caption, Vector2 pos, Vector2 size, UnityAction onClick)
        {
            var rt = Node(parent, "Button", new Vector2(.5f, .5f), new Vector2(.5f, .5f), new Vector2(.5f, .5f), pos, size);
            var img = rt.gameObject.AddComponent<Image>();
            img.color = Pine;
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            var colors = button.colors;
            colors.highlightedColor = new Color(.92f, .98f, .95f);
            colors.pressedColor = new Color(.75f, .86f, .82f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            Label(rt, caption, 20, Paper, TextAnchor.MiddleCenter,
                new Vector2(.5f, .5f), new Vector2(.5f, .5f), Vector2.zero, size, true);
            return button;
        }
    }
}
