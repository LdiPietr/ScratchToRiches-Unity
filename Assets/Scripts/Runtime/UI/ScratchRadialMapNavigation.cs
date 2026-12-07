using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Pointer-driven navigation of a single authored 90-node skill map.
/// Drag pans; wheel zooms around the cursor; zoom controls are scene-authored.
/// No gameplay purchases or UI objects are created here.
/// </summary>
[DisallowMultipleComponent]
public sealed class ScratchRadialMapNavigation : MonoBehaviour,
    IBeginDragHandler, IDragHandler, IEndDragHandler, IScrollHandler
{
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform content;
    [SerializeField] private Button zoomInButton;
    [SerializeField] private Button zoomOutButton;
    [SerializeField, Range(0.2f, 1f)] private float minimumZoom = 0.27f;

    private float zoom = 1f;
    private System.Action clickSound;

    internal void BindAudio(ScratchChoiceHoverBindings bindings, System.Func<bool> enabled, System.Action click)
    {
        bindings.Add(zoomInButton, enabled);
        bindings.Add(zoomOutButton, enabled);
        clickSound = click;
    }

    private void ClickZoomIn() { clickSound?.Invoke(); ZoomIn(); }
    private void ClickZoomOut() { clickSound?.Invoke(); ZoomOut(); }

    private void Awake()
    {
        if (viewport == null) viewport = GetComponent<RectTransform>();
        // The viewport must also offer a real whole-map overview despite a
        // previously serialized experimental minimum of 0.27.
        minimumZoom = Mathf.Min(minimumZoom, 0.2f);
    }

    private void Start()
    {
        if (content == null || viewport == null)
        {
            Debug.LogError("Radial map: missing authored viewport/content.", this);
            enabled = false;
            return;
        }
        if (zoomInButton != null) zoomInButton.onClick.AddListener(ClickZoomIn);
        if (zoomOutButton != null) zoomOutButton.onClick.AddListener(ClickZoomOut);
        // Start by showing the nucleus and the first ring of ALL five
        // branches, while still keeping the icons readable.
        SetZoom(1f, Vector2.zero);
        CenterOn(Vector2.zero);
    }

    private void OnDestroy()
    {
        if (zoomInButton != null) zoomInButton.onClick.RemoveListener(ClickZoomIn);
        if (zoomOutButton != null) zoomOutButton.onClick.RemoveListener(ClickZoomOut);
    }

    // The four authored ScrollRects handle wheel and drag independently.
    // The outer map no longer pans or zooms.
    public void OnBeginDrag(PointerEventData data) { }
    public void OnDrag(PointerEventData data) { }
    public void OnEndDrag(PointerEventData data) { }
    public void OnScroll(PointerEventData data) { }

    private void LateUpdate()
    {
        foreach (var scroll in GetComponentsInChildren<ScrollRect>(true))
        {
            if (scroll.content == null || scroll.viewport == null) continue;
            bool overflow = scroll.content.rect.height > scroll.viewport.rect.height + 1f;
            float position = scroll.verticalNormalizedPosition;
            for (int i = 0; i < 5; i++)
            {
                var top = scroll.transform.Find("EdgeFadeTop" + i);
                var bottom = scroll.transform.Find("EdgeFadeBottom" + i);
                if (top != null) top.gameObject.SetActive(overflow && position < .995f);
                if (bottom != null) bottom.gameObject.SetActive(overflow && position > .005f);
            }
        }
    }

    public void RevealNode(RectTransform node)
    {
        if (node == null || !node.gameObject.activeInHierarchy) return;
        var scroll = node.GetComponentInParent<ScrollRect>();
        if (scroll == null || scroll.content == null || scroll.viewport == null) return;
        Canvas.ForceUpdateCanvases();
        var corners = new Vector3[4];
        node.GetWorldCorners(corners);
        Rect view = scroll.viewport.rect;
        float bottom = scroll.viewport.InverseTransformPoint(corners[0]).y;
        float top = scroll.viewport.InverseTransformPoint(corners[1]).y;
        float shift = top > view.yMax ? view.yMax - top : bottom < view.yMin ? view.yMin - bottom : 0f;
        float range = scroll.content.rect.height - view.height;
        if (range > .01f && Mathf.Abs(shift) > .01f)
        {
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition - shift / range);
        }
    }

    public void ResetColumns()
    {
        foreach (var scroll in GetComponentsInChildren<ScrollRect>(true))
        {
            scroll.StopMovement();
            scroll.verticalNormalizedPosition = 1f;
        }
    }

    public void ZoomIn() => SetZoom(zoom * 1.2f, Vector2.zero);
    public void ZoomOut() => SetZoom(zoom / 1.2f, Vector2.zero);
    public float Zoom => zoom;

    public void SetZoom(float requested, Vector2 pivotInViewport)
    {
        if (content == null || viewport == null) return;
        float target = 1f;
        float oldScale = content.localScale.x;
        if (oldScale <= 0f) oldScale = 1f;
        Vector2 pointInContent = (pivotInViewport - content.anchoredPosition) / oldScale;
        zoom = target;
        content.localScale = Vector3.one * zoom;
        content.anchoredPosition = pivotInViewport - pointInContent * zoom;
        ClampPosition();
    }

    public void CenterOn(Vector2 positionInContent)
    {
        if (content == null) return;
        content.anchoredPosition = -positionInContent * content.localScale.x;
        ClampPosition();
    }

    private void ClampPosition()
    {
        if (content == null || viewport == null) return;
        Vector2 scaled = Vector2.Scale(content.rect.size,
            new Vector2(content.localScale.x, content.localScale.y));
        Vector2 halfExcess = new Vector2(
            Mathf.Max(0f, (scaled.x - viewport.rect.width) * .5f),
            Mathf.Max(0f, (scaled.y - viewport.rect.height) * .5f));
        content.anchoredPosition = new Vector2(
            Mathf.Clamp(content.anchoredPosition.x, -halfExcess.x, halfExcess.x),
            Mathf.Clamp(content.anchoredPosition.y, -halfExcess.y, halfExcess.y));
    }
}
