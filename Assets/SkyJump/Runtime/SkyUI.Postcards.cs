using UnityEngine;
using UnityEngine.UI;

namespace SkyJump
{
    // 书信与手记界面共用主界面的配色、字体和控件构造方法。
    public sealed partial class SkyUI
    {
        RectTransform letter;
        RectTransform book;
        RectTransform tip;
        Button depart;
        Button closeBook;
        readonly Button[] tabs = new Button[3];
        Text bookmarkText;
        Text musicText;
        Text introCopy;
        Text pageTitle;
        Text pageCopy;
        Text margin;
        Text tipText;
        Image pageArt;
        Image sender;
        District page;

        Text Paragraph(Transform parent, float y, float width, float height, int size)
        {
            var t = Label(parent, "", 0, y, width, height, size, Ink);
            t.alignment = TextAnchor.MiddleLeft;
            t.lineSpacing = 1.12f;
            return t;
        }

        void BindPostcards(RectTransform canvas)
        {
            letter = Panel(canvas, "Sealed letter", 536, 452);
            Label(letter, "山脚邮局  /  待寄信件 001", 0, 198, 494, 21, 13, Pine);
            Label(letter, "一封写给邮差的信", 0, 150, 500, 60, 33, Ink, true);
            Block(letter, "Fold", 0, 115, 468, 2, Mint);
            sender = Icon(letter, game.Frames.idle, -183, 51, 74, 74);
            var address = Label(letter, "收件人：白鸽阿白\n地址：云顶灯塔，最后一扇窗", 53, 53, 330, 82, 20, Pine, true);
            address.alignment = TextAnchor.MiddleLeft;
            introCopy = Paragraph(letter, -52, 466, 143, 17);
            Label(letter, "沿羽毛走主路，或循金色路牌去敲归航铃。", 0, -135, 492, 29, 14, Pine);
            depart = ActionButton(letter, "Depart", "收好信，出发", 0, -176, 350, game.BeginRun);
            Label(letter, "Esc 返回主菜单", 0, -209, 492, 20, 13, Muted);

            var bookmark = ActionButton(hud, "Journal", "", 0, -44, 300, game.ToggleJournal);
            var tab = (RectTransform)bookmark.transform;
            tab.anchorMin = tab.anchorMax = new Vector2(.5f, 1);
            bookmarkText = bookmark.GetComponentInChildren<Text>();
            bookmarkText.fontSize = 15;
            tip = Block(hud, "Trail dispatch", 0, 38, 490, 44, Ink);
            tip.anchorMin = tip.anchorMax = new Vector2(.5f, 0);
            tip.GetComponent<Image>().raycastTarget = false;
            tipText = Label(tip, "", 0, 0, 472, 42, 15, Paper);

            book = Panel(canvas, "Postal journal", 560, 488);
            Label(book, "云端邮路  /  旅途手记", 0, 219, 480, 20, 13, Pine);
            for (int i = 0; i < tabs.Length; i++)
            {
                // 每个按钮捕获各自的章节，而不是共享循环索引。
                District routePage = (District)i;
                tabs[i] = ActionButton(
                    book, "Page " + i, PostLetters.Name(routePage), (i - 1) * 166, 175, 156,
                    () =>
                    {
                        page = routePage;
                        ShowPage();
                    },
                    false);
                tabs[i].GetComponentInChildren<Text>().fontSize = 16;
            }

            pageArt = Icon(book, game.route.daylight[0], -176, 82, 146, 88);
            pageTitle = Label(book, "", 77, 82, 323, 80, 26, Ink, true);
            Block(book, "Ink rule", 0, 20, 490, 2, Mint);
            pageCopy = Paragraph(book, -53, 490, 134, 17);
            margin = Label(book, "", 0, -146, 496, 54, 15, Pine);
            var musicToggle = ActionButton(
                book, "Music", "", -122, -206, 205,
                () =>
                {
                    game.route.ToggleMusic();
                    ShowPage();
                },
                false);
            musicText = musicToggle.GetComponentInChildren<Text>();
            closeBook = ActionButton(book, "Resume", "合上手记  [J]", 122, -206, 205, game.ToggleJournal);
        }

        void ShowPage()
        {
            var route = game.route;
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].interactable = i <= (int)route.Current;
                tabs[i].image.color = i == (int)page ? Warm : Mint;
            }

            pageTitle.text = $"0{(int)page + 1}   /   {PostLetters.Name(page)}";
            pageArt.sprite = (game.IsNight ? route.starlight : route.daylight)[(int)page];
            pageCopy.text = PostLetters.Page(page);
            margin.text = route.Heard(page) ? PostLetters.Bell(page) : "铃站记录：尚未听见回音。";
            musicText.text = route.MusicOn ? "配乐：开" : "配乐：关";
        }

        void RefreshPostcards(GameState state)
        {
            var route = game.route;
            letter.gameObject.SetActive(state == GameState.Prologue);
            book.gameObject.SetActive(state == GameState.Journal);
            if (state == GameState.Prologue)
            {
                sender.sprite = game.Frames.idle;
                introCopy.text = "昨夜风暴过后，送信的阿白没有回家。邮局老板把一个温热的信封递过柜台。\n\n"
                    + PostLetters.Opening(game.Character);
            }

            if (state == GameState.Journal)
            {
                // 只在刚打开时跳到最新章节，不覆盖读者已经翻到的页面。
                if (lastState != state)
                {
                    page = route.Current;
                }

                ShowPage();
            }

            if (state == GameState.Playing)
            {
                bookmarkText.text = $"{PostLetters.Name(route.Current)}  ·  铃 {route.BellCount}/3  ·  手记 J";
                string tipLine = route.Chiming ? PostLetters.Bell(route.Notice) : PostLetters.Line(route.Current);
                tipText.text = tipLine;
                tip.gameObject.SetActive(game.Elapsed < route.NoticeUntil && !string.IsNullOrEmpty(tipLine));
            }
        }

        void Update()
        {
            if (game == null)
            {
                return;
            }

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                game.HandleEscape();
            }
            else if (Input.GetKeyDown(KeyCode.J))
            {
                game.ToggleJournal();
            }

            // 提示到期不一定伴随状态变化，因此需要在这里单独收起。
            if (game.State == GameState.Playing && tip.gameObject.activeSelf && game.Elapsed >= game.route.NoticeUntil)
            {
                tip.gameObject.SetActive(false);
            }
        }
    }
}
