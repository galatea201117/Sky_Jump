using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

namespace SkyJump
{
    // 交互步骤的呈现方式：Bar 是屏幕底部的半透明字幕条，Page 是占满屏幕的纸张页。
    public enum InteractableStepStyle
    {
        Bar,
        Page
    }

    [Serializable]
    public class InteractableStep
    {
        public InteractableStepStyle style = InteractableStepStyle.Bar;

        [TextArea(1, 6)]
        public string text;

        [Tooltip("全屏页右下角的署名，可留空")]
        public string signature;

        // 预留给后续动画/音效的扩展位，当前流程不使用。
        public string animationTrigger;
    }

    // 通用交互点：挂在任意物体上，在 Inspector 里填提示和步骤即可，不需要为每个点单独写脚本。
    public sealed class Interactable : MonoBehaviour
    {
        [Tooltip("靠近时显示的提示文字")]
        public string prompt = "按 E 互动";

        [Min(0.2f)]
        [Tooltip("玩家进入该半径内即可互动")]
        public float radius = 1.8f;

        [Tooltip("是否只触发一次；触发过之后再次互动只显示 usedText")]
        public bool once = true;

        [Tooltip("已拿走/已使用后再次互动显示的文字")]
        public string usedText = "里面没有东西了";

        [Tooltip("依次显示的步骤：Bar 只暂停角色，Page 会暂停整个游戏")]
        public List<InteractableStep> steps = new List<InteractableStep>();

        [Tooltip("整个流程结束后的回调，预留给结局、动画、音效等特殊逻辑")]
        public UnityEvent onInteract = new UnityEvent();

        public bool Consumed { get; private set; }

        public void MarkConsumed() => Consumed = true;

        public void ResetConsumed() => Consumed = false;
    }
}
