using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(RectTransform))]
public class HorizontalCardOverlapper : MonoBehaviour
{
    private RectTransform rectTransform;
    private void Awake()
    {
        rectTransform=(RectTransform)transform;
    }
    private void OnTransformChildrenChanged()
    {
        RepositionCards(); 
    }

    private void RepositionCards()
    {
        if(rectTransform==null) rectTransform=(RectTransform)transform;
        if (rectTransform.childCount == 0) return;
        float childWidth = ((RectTransform)rectTransform.GetChild(0)).rect.width;
        float a = rectTransform.childCount > 1 ? (rectTransform.rect.width - childWidth) / (rectTransform.childCount - 1) : 0;
        float offset = 0;
        foreach (RectTransform child in rectTransform)
        {
            var rect = child.rect;
            child.SetInsetAndSizeFromParentEdge(RectTransform.Edge.Left, offset, rect.width);
            offset += a;
        }
    }

    private void OnRectTransformDimensionsChange()
    {
        RepositionCards();
    }
}