using System.Collections.Generic;

namespace SkyJump
{
    // 山脚邮局起点邮箱的交互内容。以后新增交互点可以在 Inspector 里直接填 Interactable，不再需要改这里。
    public static class MailboxContent
    {
        public const string Prompt = "按 E 互动";
        public const string EmptyText = "里面没有东西了";
        public const string TakeBar = "邮箱里有两封信";
        public const string PickBar = "你拿起写给自己的那封";
        public const string DoneBar = "你拿走了这两封信";
        public const string Envelope = "收件人：新来的邮差\n寄件人：山脚邮局 老板";
        public const string Body =
            "新来的邮差：\n" +
            "第一趟路不容易，辛苦了。\n" +
            "阿白认云路，你认门，以后这云上邮路，你也算半个守门人了。\n" +
            "这个信箱里还有一封信是给阿白的，麻烦你给它带上去了，早点回来，汤还热着。";

        public static void Apply(Interactable target)
        {
            target.prompt = Prompt;
            target.radius = 1.8f;
            target.once = true;
            target.usedText = EmptyText;
            target.steps = new List<InteractableStep>
            {
                new InteractableStep { style = InteractableStepStyle.Bar, text = TakeBar },
                new InteractableStep { style = InteractableStepStyle.Bar, text = PickBar },
                new InteractableStep { style = InteractableStepStyle.Page, text = Envelope },
                new InteractableStep { style = InteractableStepStyle.Page, text = Body, signature = "——山脚邮局 老板" },
                new InteractableStep { style = InteractableStepStyle.Bar, text = DoneBar }
            };
        }
    }
}
