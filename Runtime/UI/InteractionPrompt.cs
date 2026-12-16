using System.Text;
using UnityEngine;
namespace Phoretell.InteractionSystem.UI
{
    [AddComponentMenu("Phoretell/Interaction System/Prompt UI")]
    public sealed class InteractionPrompt : MonoBehaviour
    {
        public Interactor Interactor;
        public bool ShowAllActions = true;
        public bool HideWhenNoTarget = true;
        [Range(200, 700)] public float Width = 380;
        readonly StringBuilder builder = new StringBuilder(512);
        string text = "Look at an interactable";
        double refreshAt;
        GUIStyle label;
        void Update()
        {
            if (Time.unscaledTimeAsDouble < refreshAt) return;
            refreshAt = Time.unscaledTimeAsDouble + .1;
            builder.Clear();
            if (!Interactor || Interactor.Target == null || !Interactor.Target.Owner) { text = "Look at an interactable"; return; }
            builder.AppendLine(Interactor.Target.DisplayName);
            var actions = Interactor.Actions;
            int shown = 0;
            for (int i = 0; i < actions.Count; i++)
            {
                var a = actions[i]; if (a == null) continue;
                bool available = Interactor.GetAvailability(a, out var reason);
                if (!available && !a.ShowWhenUnavailable) continue;
                if (a.Gesture == InteractionGesture.Release || a.Gesture == InteractionGesture.HoldRelease) continue;
                if (a.Gesture == InteractionGesture.DoublePress) builder.Append("Double tap ");
                else if (a.Gesture == InteractionGesture.Hold) builder.Append("Hold ");
                builder.Append(Interactor.InputSource?.GetBindingLabel(a.Channel) ?? a.Channel.ToString()).Append(" — ")
                    .Append(string.IsNullOrEmpty(a.Prompt) ? a.DisplayName : a.Prompt);
                if (!available) builder.Append(" ( ").Append(reason).Append(" )");
                builder.AppendLine(); shown++;
                if (!ShowAllActions) break;
            }
            if (shown == 0) builder.Append("No actions available");
            text = builder.ToString();
        }
        void OnGUI()
        {
            if (!Interactor) return;
            if (HideWhenNoTarget &&  (Interactor.Target == null || !Interactor.Target.Owner))
            {
                GUI.Label(new Rect(Screen.width / 2f - 6,
                    Screen.height / 2f - 10, 20, 20), "+");

                return;
            }
            if (label == null) label = new GUIStyle(GUI.skin.label) { fontSize = 16, wordWrap = true, padding = new RectOffset(12, 12, 10, 10) };
            float width = Mathf.Min(Width, Screen.width - 24);
            float height = label.CalcHeight(new GUIContent(text), width) + 14;
            var rect = new Rect((Screen.width - width) / 2, Screen.height - height - 28, width, height);
            GUI.Box(rect, GUIContent.none); GUI.Label(rect, text, label);
            float progress = Mathf.Max(Interactor.PrimaryGesture.HoldProgress(Time.unscaledTimeAsDouble), Interactor.SecondaryGesture.HoldProgress(Time.unscaledTimeAsDouble));
            if (progress > 0) { var old = GUI.color; GUI.color = new Color(.35f, .8f, .6f); GUI.DrawTexture(new Rect(rect.x + 8, rect.yMax - 7, (width - 16) * progress, 3), Texture2D.whiteTexture); GUI.color = old; }
            GUI.Label(new Rect(Screen.width / 2f - 6, Screen.height / 2f - 10, 20, 20), "+");
        }
    }
}
