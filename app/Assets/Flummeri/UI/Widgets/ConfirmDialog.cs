using System.Threading;
using System.Threading.Tasks;
using Flummeri.UI.Localization;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Flummeri.UI.Widgets
{
    /// <summary>
    /// Asks before something that can't simply be undone (signing out,
    /// removing a server): a card over the area it covers, which stops the ray
    /// reaching anything behind, with the question, what will happen, Cancel
    /// and the action (in the danger colour when it destroys something).
    /// </summary>
    public static class ConfirmDialog
    {
        /// <summary>True if the user confirmed; false on Cancel, or if <paramref name="cancellation"/> ends it first.</summary>
        public static Task<bool> AskAsync(
            UiKit kit, Transform cover, string title, string message, string confirmLabel, bool danger, CancellationToken cancellation)
        {
            var answer = new TaskCompletionSource<bool>();
            var registration = default(CancellationTokenRegistration);
            var root = UiKit.Node("Confirm", cover);
            root.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            UiKit.Stretch(root);
            var shade = kit.Theme.Backdrop;
            var scrim = root.gameObject.AddComponent<Image>();
            scrim.color = new Color(shade.r, shade.g, shade.b, 0.85f);
            var layout = root.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.childAlignment = TextAnchor.MiddleCenter;
            layout.childControlWidth = layout.childControlHeight = true;
            layout.childForceExpandWidth = layout.childForceExpandHeight = false;

            var gap = kit.Mm(kit.Theme.Spacing);
            var card = kit.Column("Card", root, gap: gap);
            card.gameObject.AddComponent<Image>().color = kit.Theme.SurfaceRaised;
            card.GetComponent<VerticalLayoutGroup>().padding = new RectOffset((int)(gap * 2f), (int)(gap * 2f), (int)(gap * 2f), (int)(gap * 2f));
            UiKit.SetPreferredWidth(card, kit.Mm(kit.Theme.PosterWidth) * 5f);
            kit.Text(card, title, TextStyle.Title);
            kit.Text(card, message);

            var actions = kit.Row("Actions", card);
            actions.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleRight;
            kit.Button(actions, Strings.Get("confirm.cancel"), () => Close(false));
            var confirm = kit.Button(actions, confirmLabel, () => Close(true), primary: !danger);
            if (danger)
            {
                confirm.colors = kit.ButtonColours(kit.Theme.Danger);
                confirm.GetComponentInChildren<TextMeshProUGUI>().color = kit.Theme.AccentText;
            }

            root.SetAsLastSibling();
            registration = cancellation.Register(() => Close(false));
            return answer.Task;

            void Close(bool confirmed)
            {
                registration.Dispose();
                if (root != null)
                {
                    Object.Destroy(root.gameObject);
                }

                answer.TrySetResult(confirmed);
            }
        }
    }
}
