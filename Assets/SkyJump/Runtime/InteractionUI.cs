using UnityEngine;
using UnityEngine.UI;

namespace SkyJump
{
    // 交互用的界面层：靠近提示、底部半透明字幕条、全屏信纸页。独立 Canvas，显示在原有 HUD 之上。
    public sealed class InteractionUI : MonoBehaviour
    {
        static readonly Color32 Ink = new Color32(39, 63, 74, 255);
        static readonly Color32 Paper = new Color32(255, 246, 220, 255);
        static readonly Color32 Pine = new Color32(38, 103, 103, 255);
        static readonly Color32 Mint = new Color32(197, 224, 208, 255);
        static readonly Color32 Muted = new Color32(84, 103, 102, 255);

        InteractionController owner;
        Font font;

        RectTransform blocker;
        RectTransform prompt;
        Text promptText;
        Text promptArrow;
        Transform promptAnchor;
        RectTransform bar;
        Text barText;
        Text barHint;
        RectTransform pageRoot;
        Text pageText;
        Text pageHint;
        Text pageSignature;
        RectTransform arrow;

        public static InteractionUI Create(Transform parent, InteractionController controller)
        {
            var go = new GameObject("Interaction UI",
                typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var ui = go.AddComponent<InteractionUI>();
            ui.owner = controller;
            ui.Build();
            return ui;
        }

        void Build()
        {
            font = Font.CreateDynamicFontFromOSFont(new[]
            {
                "Microsoft YaHei", "Microsoft YaHei UI", "PingFang SC", "Noto Sans CJK SC", "SimHei", "SimSun"
            }, 20);

            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 50;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(720, 540);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var root = (RectTransform)transform;

            // 字幕条期间的点击遮挡层：点屏幕任意位置继续，同时挡住下方 HUD 的按钮。
            blocker = Full(root, "Blocker", new Color(0f, 0f, 0f, .01f));
            blocker.GetComponent<Image>().raycastTarget = true;
            var click = blocker.gameObject.AddComponent<Button>();
            click.transition = Selectable.Transition.None;
            click.targetGraphic = blocker.GetComponent<Image>();
            click.onClick.AddListener(() => { if (owner != null) owner.Advance(); });
            blocker.gameObject.SetActive(false);

            // 靠近提示：贴在交互物正上方（世界坐标 → 屏幕坐标），文字下面有闪烁的倒三角
            prompt = Rect(root, "Prompt", 0, 0, 140, 60);
            prompt.anchorMin = prompt.anchorMax = new Vector2(.5f, .5f);
            prompt.pivot = new Vector2(.5f, 0);
            prompt.sizeDelta = new Vector2(140, 60);
            prompt.anchoredPosition = Vector2.zero;
            var promptBox = Box(prompt, "Box", 0, 0, 124, 28, new Color(0.15f, 0.25f, 0.29f, .80f));
            promptText = Label(promptBox, "", 0, 0, 124, 28, 13, Paper);
            promptArrow = Label(prompt, "▼", 0, -22, 24, 16, 12, Mint, true);

            // 底部半透明字幕条
            bar = Box(root, "Subtitle", 0, 14, 600, 88, new Color(0.05f, 0.08f, 0.10f, .74f));
            bar.anchorMin = bar.anchorMax = new Vector2(.5f, 0);
            bar.pivot = new Vector2(.5f, 0);
            bar.anchoredPosition = new Vector2(0, 14);
            barText = Label(bar, "", 0, 16, 570, 38, 21, Paper);
            barHint = Label(bar, "", 0, -24, 570, 22, 13, Mint);

            // 全屏信纸页
            pageRoot = Full(root, "Page", new Color(0.05f, 0.08f, 0.10f, .62f));
            pageRoot.GetComponent<Image>().raycastTarget = true;

            var panel = Box(pageRoot, "Paper panel", 0, 0, 560, 440, Ink);
            Box(panel, "Paper", 0, 0, 554, 434, Paper);
            Box(panel, "Binding", 0, 214, 554, 7, Mint);
            Label(panel, "云端邮路  /  来信", 0, 188, 520, 22, 13, Pine);
            pageText = Label(panel, "", -10, -6, 450, 300, 18, Ink, false, TextAnchor.UpperLeft);
            pageText.horizontalOverflow = HorizontalWrapMode.Wrap;
            pageText.verticalOverflow = VerticalWrapMode.Overflow;
            pageText.lineSpacing = 1.35f;
            pageSignature = Label(panel, "", 0, -146, 450, 30, 17, Ink, false, TextAnchor.MiddleRight);

            // 信封页右侧的箭头按钮
            arrow = Box(panel, "Arrow", 250, -20, 44, 64, Pine);
            arrow.GetComponent<Image>().raycastTarget = true;
            var arrowBtn = arrow.gameObject.AddComponent<Button>();
            arrowBtn.transition = Selectable.Transition.None;
            arrowBtn.targetGraphic = arrow.GetComponent<Image>();
            arrowBtn.onClick.AddListener(() => { if (owner != null) owner.Advance(); });
            Label(arrow, "→", 0, 0, 44, 64, 26, Paper, true);

            pageHint = Label(panel, "", 0, -196, 520, 26, 14, Pine);
            pageRoot.gameObject.SetActive(false);
            bar.gameObject.SetActive(false);
            prompt.gameObject.SetActive(false);
        }

        public void ShowPrompt(string text, Transform anchor)
        {
            promptAnchor = anchor;
            promptText.text = text;
            prompt.gameObject.SetActive(true);
            FollowAnchor();
        }

        public void HidePrompt()
        {
            prompt.gameObject.SetActive(false);
            promptAnchor = null;
        }

        void LateUpdate()
        {
            if (prompt == null || !prompt.gameObject.activeSelf)
            {
                return;
            }

            FollowAnchor();

            if (promptArrow != null)
            {
                var c = promptArrow.color;
                c.a = .22f + .78f * Mathf.PingPong(Time.unscaledTime * 2f, 1f);
                promptArrow.color = c;
            }
        }

        // 把提示框定位到交互物贴图的正上方；箭头尖端朝向贴图。
        void FollowAnchor()
        {
            if (promptAnchor == null)
            {
                return;
            }

            var cam = Camera.main;
            if (cam == null)
            {
                return;
            }

            Vector3 world = promptAnchor.position + Vector3.up * .9f;
            var sprite = promptAnchor.GetComponentInChildren<SpriteRenderer>();
            if (sprite != null)
            {
                world = new Vector3(sprite.bounds.center.x, sprite.bounds.max.y + .06f, 0f);
            }

            Vector3 screen = cam.WorldToScreenPoint(world);
            if (screen.z <= 0f)
            {
                return;
            }

            Vector2 local;
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    (RectTransform)transform, screen, null, out local))
            {
                prompt.anchoredPosition = local;
            }
        }

        public void ShowBar(string text, string hint)
        {
            pageRoot.gameObject.SetActive(false);
            bar.gameObject.SetActive(true);
            barText.text = text;
            barHint.text = hint;
            blocker.gameObject.SetActive(true);
        }

        public void ShowPage(string text, string hint, bool showArrow, string signature)
        {
            bar.gameObject.SetActive(false);
            blocker.gameObject.SetActive(false);
            pageRoot.gameObject.SetActive(true);
            pageText.text = text;
            pageHint.text = hint;
            arrow.gameObject.SetActive(showArrow);

            // 信封页内容少，垂直居中、行距大一点；信纸页从左上开始排。
            if (showArrow)
            {
                pageText.fontSize = 19;
                pageText.lineSpacing = 1.7f;
                pageText.alignment = TextAnchor.MiddleLeft;
            }
            else
            {
                pageText.fontSize = 18;
                pageText.lineSpacing = 1.35f;
                pageText.alignment = TextAnchor.UpperLeft;
            }

            pageSignature.text = signature ?? "";
            pageSignature.gameObject.SetActive(!string.IsNullOrEmpty(signature));
        }

        public void HideAll()
        {
            if (bar != null) bar.gameObject.SetActive(false);
            if (blocker != null) blocker.gameObject.SetActive(false);
            if (pageRoot != null) pageRoot.gameObject.SetActive(false);
            if (prompt != null) prompt.gameObject.SetActive(false);
        }

        RectTransform Full(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var r = (RectTransform)go.transform;
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = Vector2.zero;
            r.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return r;
        }

        static RectTransform Rect(Transform parent, string name, float x, float y, float w, float h)
        {
            var r = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            r.SetParent(parent, false);
            r.anchorMin = r.anchorMax = new Vector2(.5f, .5f);
            r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = new Vector2(w, h);
            r.anchoredPosition = new Vector2(x, y);
            return r;
        }

        static RectTransform Box(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var r = Rect(parent, name, x, y, w, h);
            var img = r.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return r;
        }

        Text Label(Transform parent, string text, float x, float y, float w, float h, int size, Color color,
            bool bold = false, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var r = Rect(parent, "Label", x, y, w, h);
            var t = r.gameObject.AddComponent<Text>();
            t.font = font;
            t.fontSize = size;
            t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
            t.alignment = anchor;
            t.color = color;
            t.text = text;
            t.raycastTarget = false;
            return t;
        }

        void OnDestroy()
        {
            if (font)
            {
                Destroy(font);
            }
        }
    }
}
