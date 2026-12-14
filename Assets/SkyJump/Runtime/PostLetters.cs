namespace SkyJump
{
    // 枚举值同时用作章节文案、背景、配乐和铃站的索引，需保持邮路顺序。
    public enum District
    {
        Post,
        Mills,
        Beacon
    }

    // 攀爬时显示简短提示，手记中保留完整章节。
    public static class PostLetters
    {
        static readonly string[] Names = { "山脚邮局", "逆风磨坊", "守灯群岛" };

        static readonly string[] Lines =
        {
            "收件人：灯塔顶上的白鸽阿白。",
            "磨坊窗台上，有一枚湿漉漉的小爪印。",
            "塔灯没灭。阿白还在等最后一位乘客。"
        };

        static readonly string[] Pages =
        {
            "昨晚的暴风掀掉了邮局的门牌。今天，阿白第一次没回来取信。老板用热汤碗压着信封，地址只写了两个字：云顶。\n\n门外的小路分了岔。三座旧铃站能把声音送过雾海，也许阿白听得见。",
            "磨坊的面粉袋空了一只。袋边缝着白羽毛，里头还留着一点体温。原来阿白昨晚飞了好几个来回，把落水的田鼠一只只带上云。\n\n磨坊主朝上一指：最小的那只，还在灯塔。",
            "塔窗里伸出两只小爪子。阿白把翅膀搭在窗沿，让最后一只田鼠踩着羽毛爬进灯室。它自己却不敢走：雾吞掉了回家的路。\n\n信封里有什么，能让它放心收起翅膀呢？"
        };

        static readonly string[] Bells =
        {
            "邮局的低音铃。老板从厨房敲了敲锅沿，算是回信。",
            "磨坊的中音铃。面粉袋里探出三只小脑袋。",
            "灯塔的高音铃。远处有一对白翅膀应声展开。"
        };

        public static string Name(District district) => Names[(int)district];

        public static string Line(District district) => Lines[(int)district];

        public static string Page(District district) => Pages[(int)district];

        public static string Bell(District district) => Bells[(int)district];

        public static string Opening(Traveler traveler) => traveler == Traveler.Fox
            ? "小狐狸闻了闻信封。不是雨味，是胡萝卜汤。它把信塞进蓝围巾，追着白羽毛上了云。"
            : "小女孩认出了信封上的歪字。阿白送过那么多信，这还是头一封写给它的。她系紧发带，接过了信。";

        public static string Ending(Traveler traveler, int bells)
        {
            const string note = "信上只有一行字：「汤还热着。回来吃饭。」\n";

            // 铃声只影响回信内容；没有敲铃也能送达，此时按旅伴选择回信。
            if (bells == 3)
            {
                return note + "三座铃站依次应答。阿白领着田鼠循声下山；今夜，邮局的每把椅子都坐满了。";
            }

            if (bells > 0)
            {
                return note + "雾里传来熟悉的铃声。阿白把信叠好，跟在旅伴身后，一程一程找到了回家的路。";
            }

            return note + (traveler == Traveler.Fox
                ? "小狐狸解下蓝围巾，让阿白衔住一角。这回，换它给邮差带路。"
                : "小女孩把红发带系在阿白脚边。两位送信人挨着坐，等雾开出一条回家的路。");
        }
    }
}
