using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SkyJump
{
    // 运行时构建界面，通过 GameManager.Changed 刷新面板和旅程数据。
    public sealed partial class SkyUI : MonoBehaviour
    {
        static readonly Color32 Ink = new Color32(39, 63, 74, 255);
        static readonly Color32 Paper = new Color32(255, 246, 220, 255);
        static readonly Color32 Pine = new Color32(38, 103, 103, 255);
        static readonly Color32 Mint = new Color32(197, 224, 208, 255);
        static readonly Color32 Muted = new Color32(84, 103, 102, 255);
        static readonly Color32 Warm = new Color32(246, 216, 169, 255);

        GameManager game;
        Font font;
        GameState? lastState;

        RectTransform menu;
        RectTransform hud;
        RectTransform result;
        RectTransform runOverlay;
        RectTransform pause;
        RectTransform death;

        Button start;
        Button retry;
        Button fox;
        Button girl;
        Button pauseContinue;
        Button deathRetry;

        Text foxLabel;
        Text girlLabel;
        Text score;
        Text period;
        Text resultTitle;
        Text resultBody;
        Text ending;
        Text deathBody;
        Text deathStats;
        Image deathIcon;
        readonly Image[] hearts = new Image[GameManager.MaxLives];

        public void Initialize(GameManager owner)
        {
            game = owner;

            // 界面固定使用简体中文，字体按顺序选用系统中可用的中文字库。
            font = Font.CreateDynamicFontFromOSFont(new[]
            {
                "Microsoft YaHei", "Microsoft YaHei UI", "PingFang SC", "Noto Sans CJK SC", "SimHei", "SimSun"
            }, 20);

            var root = new GameObject(
                "Field guide", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            root.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 540);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var canvas = (RectTransform)root.transform;

            menu = Panel(canvas, "Departure card", 444, 424);
            Label(menu, "云 端 邮 路  /  旅 行 指 南", 0, 178, 400, 20, 13, Pine);
            Label(menu, "云端拾遗", 0, 131, 390, 70, 49, Ink, true);
            Label(menu, "风暴后的第一封信，没有邮差来取。", 0, 84, 410, 30, 17, Muted);
            Block(menu, "Rule", 0, 57, 366, 2, Mint);
            Label(menu, "选 择 旅 伴", 0, 35, 340, 25, 14, Pine, true);
            fox = Choice(-91, game.fox.idle, Traveler.Fox, out foxLabel);
            girl = Choice(91, game.girl.idle, Traveler.Girl, out girlLabel);
            start = ActionButton(menu, "Start", "接下这封信", 0, -123, 348, game.OpenLetter);
            Label(menu, "A / D 或 ← / → 移动  ·  ↑ 跳跃  ·  Esc 暂停", 0, -176, 415, 28, 15, Muted);

            hud = Rect(canvas, "Trail HUD", 0, 0, 0, 0);
            hud.anchorMin = Vector2.zero;
            hud.anchorMax = Vector2.one;
            var life = Block(hud, "Life", 108, -44, 176, 54, Ink);
            life.anchorMin = life.anchorMax = new Vector2(0, 1);
            Label(life, "生命", -52, 0, 59, 30, 16, Paper, true);
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i] = Icon(life, game.heart, -11 + i * 32, 0, 27, 24);
            }

            var satchel = Block(hud, "Satchel", -103, -44, 166, 54, Ink);
            satchel.anchorMin = satchel.anchorMax = Vector2.one;
            Icon(satchel, game.feather, -56, 0, 25, 25);
            score = Label(satchel, "", 14, 7, 115, 27, 18, Paper, true);
            period = Label(satchel, "", 14, -13, 115, 19, 12, Mint);

            BindPostcards(canvas);
            result = Panel(canvas, "Postcard", 526, 410);
            Label(result, "云端邮路  /  送达回执", 0, 177, 470, 23, 13, Pine);
            Icon(result, game.dove, 0, 132, 64, 50);
            resultTitle = Label(result, "", 0, 83, 490, 54, 32, Ink, true);
            ending = Paragraph(result, 16, 465, 92, 18);
            resultBody = Label(result, "", 0, -55, 490, 34, 16, Pine, true);
            retry = ActionButton(result, "Retry", "再送一次", 0, -114, 320, game.BeginRun);
            ActionButton(result, "Menu", "返回主菜单", 0, -166, 320, game.ReturnToMenu, false);
            BindRunMenus(canvas);
            game.Changed += Refresh;
        }

        void BindRunMenus(RectTransform canvas)
        {
            runOverlay = Block(canvas, "Run overlay", 0, 0, 0, 0, new Color(0.08f, 0.14f, 0.18f, .65f));
            runOverlay.anchorMin = Vector2.zero;
            runOverlay.anchorMax = Vector2.one;

            pause = Panel(runOverlay, "Pause menu", 424, 348);
            Label(pause, "云端邮路  /  途中休息", 0, 141, 384, 22, 13, Pine);
            Label(pause, "游戏暂停", 0, 97, 384, 52, 36, Ink, true);
            pauseContinue = ActionButton(pause, "PauseContinue", "继续游戏", 0, 30, 300, game.HandleEscape);
            ActionButton(pause, "PauseRestart", "重新开始", 0, -24, 300, game.BeginRun, false);
            ActionButton(pause, "PauseMenu", "返回主菜单", 0, -78, 300, game.ReturnToMenu, false);
            Label(pause, "按 Esc 继续当前旅程", 0, -132, 384, 24, 14, Muted);

            death = Panel(runOverlay, "Death menu", 526, 410);
            Label(death, "云端邮路  /  生命耗尽", 0, 177, 470, 22, 13, Pine);
            deathIcon = Icon(death, game.Frames.fall, 0, 132, 64, 54);
            Label(death, "旅程结束", 0, 83, 490, 54, 32, Ink, true);
            deathBody = Paragraph(death, 16, 465, 92, 18);
            deathStats = Label(death, "", 0, -55, 490, 34, 16, Pine, true);
            deathRetry = ActionButton(death, "DeathRetry", "再试一次", 0, -114, 320, game.BeginRun);
            ActionButton(death, "DeathMenu", "返回主菜单", 0, -166, 320, game.ReturnToMenu, false);
        }

        string TrailStats() => $"归航铃 {game.route.BellCount}/3    ·    羽毛 {game.Score / GameManager.FeatherPoints}    ·    分数 {game.Score}";

        void OnDestroy()
        {
            if (game)
            {
                game.Changed -= Refresh;
            }

            if (font)
            {
                Destroy(font);
            }
        }

        Button Choice(float x, Sprite sprite, Traveler choice, out Text label)
        {
            var box = Block(menu, choice.ToString(), x, -32, 166, 102, Warm);
            var button = ButtonOn(box, () =>
            {
                game.SelectTraveler(choice);
                start.Select();
            });
            Icon(box, sprite, 0, 14, 64, 64);
            label = Label(box, "", 0, -32, 160, 26, 16, Ink, true);
            return button;
        }

        void Refresh()
        {
            var state = game.State;
            menu.gameObject.SetActive(state == GameState.Menu);
            hud.gameObject.SetActive(state == GameState.Playing);
            result.gameObject.SetActive(state == GameState.Won);
            pause.gameObject.SetActive(state == GameState.Paused);
            death.gameObject.SetActive(state == GameState.Lost);
            runOverlay.gameObject.SetActive(state == GameState.Paused || state == GameState.Lost);

            bool isFox = game.Character == Traveler.Fox;
            fox.image.color = isFox ? Mint : Warm;
            girl.image.color = isFox ? Warm : Mint;
            foxLabel.text = isFox ? "◆  小狐狸" : "小狐狸";
            girlLabel.text = isFox ? "小女孩" : "◆  小女孩";
            score.text = $"分数  {game.Score}";
            period.text = game.IsNight ? "星夜航线" : "白昼航线";
            for (int i = 0; i < hearts.Length; i++)
            {
                hearts[i].color = i < game.Lives ? Color.white : new Color(.46f, .48f, .50f);
            }

            RefreshPostcards(state);
            if (state == GameState.Won)
            {
                resultTitle.text = game.route.BellCount == 3 ? "三声铃，满桌灯" : "给邮差的回信";
                ending.text = PostLetters.Ending(game.Character, game.route.BellCount);
                resultBody.text = TrailStats();
            }
            else if (state == GameState.Lost)
            {
                deathIcon.sprite = game.Frames.fall;
                deathBody.text = PostLetters.Name(game.route.Current)
                    + "的风太急了。旅伴把信护在怀里，顺着云落回邮局。老板把汤重新热上：「明天再走也来得及。」";
                deathStats.text = TrailStats();
            }

            // 只在切换界面时设置默认焦点，普通的分数或路线刷新不抢走焦点。
            if (lastState != state)
            {
                if (state == GameState.Menu)
                {
                    start.Select();
                }
                else if (state == GameState.Prologue)
                {
                    depart.Select();
                }
                else if (state == GameState.Journal)
                {
                    closeBook.Select();
                }
                else if (state == GameState.Paused)
                {
                    pauseContinue.Select();
                }
                else if (state == GameState.Won)
                {
                    retry.Select();
                }
                else if (state == GameState.Lost)
                {
                    deathRetry.Select();
                }
                else
                {
                    EventSystem.current.SetSelectedGameObject(null);
                }

                lastState = state;
            }
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        static RectTransform Block(Transform p, string name, float x, float y, float w, float h, Color color)
        {
            var r = Rect(p, name, x, y, w, h);
            var image = r.gameObject.AddComponent<Image>();
            image.color = color;
            return r;
        }

        static RectTransform Panel(Transform p, string name, float w, float h)
        {
            var panel = Block(p, name, 0, 0, w, h, Ink);
            Block(panel, "Paper", 0, 0, w - 6, h - 6, Paper);
            Block(panel, "Binding", 0, h / 2 - 7, w - 6, 7, Mint);
            return panel;
        }

        Text Label(Transform p, string s, float x, float y, float w, float h, int size, Color color, bool bold = false)
        {
            var t = Rect(p, "Label", x, y, w, h).gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = TextAnchor.MiddleCenter;
            t.color = color;
            t.text = s;
            t.raycastTarget = false;
            return t;
        }

        static Image Icon(Transform p, Sprite sprite, float x, float y, float w, float h)
        {
            var im = Rect(p, "Icon", x, y, w, h).gameObject.AddComponent<Image>();
            im.sprite = sprite;
            im.preserveAspect = true;
            im.raycastTarget = false;
            return im;
        }

        static Button ButtonOn(RectTransform r, UnityAction action)
        {
            var button = r.gameObject.AddComponent<Button>();
            button.targetGraphic = r.GetComponent<Image>();
            var colors = button.colors;
            colors.highlightedColor = colors.selectedColor = new Color(.88f, .93f, 1);
            button.colors = colors;
            button.onClick.AddListener(action);
            return button;
        }

        Button ActionButton(Transform p, string name, string caption, float x, float y, float w, UnityAction action, bool primary = true)
        {
            var r = Block(p, name, x, y, w, 42, primary ? Pine : Mint);
            Label(r, caption, 0, 0, w, 42, 20, primary ? Paper : Ink, true);
            return ButtonOn(r, action);
        }
    }
}
