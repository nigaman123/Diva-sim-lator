using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class DivaMapTap : MonoBehaviour, IPointerClickHandler
{
    public Action<Vector2> onPicked;

    public void OnPointerClick(PointerEventData eventData)
    {
        RectTransform rect = GetComponent<RectTransform>();
        Vector2 local;
        if (rect == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rect, eventData.position, eventData.pressEventCamera, out local))
            return;

        Rect bounds = rect.rect;
        float u = Mathf.InverseLerp(bounds.xMin, bounds.xMax, local.x);
        float v = Mathf.InverseLerp(bounds.yMin, bounds.yMax, local.y);
        onPicked?.Invoke(new Vector2(Mathf.Clamp01(u), Mathf.Clamp01(v)));
    }
}
