using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

// Gamepad focus for every menu: selects the first button on top, marks the selected one, and lets Cancel press Back.
public class PadMenuFocus : MonoBehaviour
{
    static readonly Color Mark = new Color(1f, 0.65f, 0.1f);
    const float MarkScale = 1.08f;

    private readonly List<RaycastResult> hits = new List<RaycastResult>();
    private Selectable marked;
    private Outline outline;
    private ColorBlock colors;

    [RuntimeInitializeOnLoadMethod]
    static void Create() => DontDestroyOnLoad(new GameObject(nameof(PadMenuFocus), typeof(PadMenuFocus)));

    private void Update()
    {
        EventSystem events = EventSystem.current;
        if (events == null)
            return;

        if (!GameInput.UsingGamepad)
        {
            // Back to the mouse: drop only the selection made here.
            if (marked != null && events.currentSelectedGameObject == marked.gameObject)
                events.SetSelectedGameObject(null);
            SetMarked(null);
            return;
        }

        GameObject current = events.currentSelectedGameObject;
        Selectable selected = current != null ? current.GetComponent<Selectable>() : null;
        if (selected != marked)
            ScrollTo(selected);

        if (!OnTop(selected))
        {
            selected = First();
            events.SetSelectedGameObject(selected != null ? selected.gameObject : null);
            ScrollTo(selected);
        }
        SetMarked(selected);

        if (GameInput.CancelPressed)
            PressBack();
    }

    private void PressBack()
    {
        foreach (Selectable s in Selectable.allSelectablesArray)
        {
            if (s is Button button && button.name == "BackButton" && OnTop(button))
            {
                button.onClick.Invoke();
                return;
            }
        }
    }

    private Selectable First()
    {
        Selectable best = null;
        Vector3 bestPos = default;
        foreach (Selectable s in Selectable.allSelectablesArray)
        {
            if (!OnTop(s))
                continue;

            // With a save, start on Load Game: a stray A on New Game would erase it.
            if (s is Button button && button.onClick.GetPersistentEventCount() > 0 &&
                button.onClick.GetPersistentMethodName(0) == nameof(MainMenuManager.OpenLoadGame) && SaveSystem.HasSave())
                return s;

            Vector3 pos = Center(s);
            if (best == null || pos.y > bestPos.y + 1f || (pos.y > bestPos.y - 1f && pos.x < bestPos.x))
            {
                best = s;
                bestPos = pos;
            }
        }
        return best;
    }

    // Usable and not covered by another screen.
    private bool OnTop(Selectable s)
    {
        if (s == null || !s.isActiveAndEnabled || !s.IsInteractable() || s is Scrollbar)
            return false;

        hits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = Center(s) }, hits);
        return hits.Count > 0 && hits[0].gameObject.transform.IsChildOf(s.transform);
    }

    private static Vector2 Center(Selectable s)
    {
        var rect = (RectTransform)s.transform;
        return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(rect.rect.center));
    }

    private static void ScrollTo(Selectable s)
    {
        ScrollRect scroll = s != null ? s.GetComponentInParent<ScrollRect>() : null;
        if (scroll == null)
            return;

        Canvas.ForceUpdateCanvases();
        RectTransform view = scroll.viewport != null ? scroll.viewport : (RectTransform)scroll.transform;
        Bounds item = RectTransformUtility.CalculateRelativeRectTransformBounds(view, s.transform);
        float shift = Mathf.Max(0f, view.rect.yMin - item.min.y) - Mathf.Max(0f, item.max.y - view.rect.yMax);
        scroll.content.anchoredPosition += new Vector2(0f, shift);
        Canvas.ForceUpdateCanvases();
    }

    private void SetMarked(Selectable s)
    {
        if (s == marked)
            return;

        if (marked != null)
        {
            marked.transform.localScale /= MarkScale;
            marked.colors = colors;
        }
        if (outline != null)
            Destroy(outline);

        marked = s;
        if (s == null)
            return;

        s.transform.localScale *= MarkScale;
        // The mouse-over tint: the main menu's selected tint is white and hides its white labels.
        colors = s.colors;
        ColorBlock focused = colors;
        focused.selectedColor = colors.highlightedColor;
        s.colors = focused;
        if (s.targetGraphic != null)
        {
            outline = s.targetGraphic.gameObject.AddComponent<Outline>();
            outline.effectColor = Mark;
            outline.effectDistance = new Vector2(4f, -4f);
        }
    }
}
