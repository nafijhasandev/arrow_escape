using UnityEngine;
using UnityEngine.UI;

public sealed class CampaignButton : Button
{
    internal RectTransform Label { private get; set; }

    internal void AnimatePrimary(float elapsed, float delta)
    {
        float idle = 1f + Mathf.Sin(elapsed * 2.5f) * 0.015f;
        float target = currentSelectionState == SelectionState.Pressed ? 0.96f :
            currentSelectionState == SelectionState.Highlighted ? 1.035f : idle;
        float scale = Mathf.Lerp(transform.localScale.x, target, 1f - Mathf.Exp(-delta * 14f));
        transform.localScale = new Vector3(scale, scale, 1f);
    }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);
        if (Label != null)
            Label.anchoredPosition = state == SelectionState.Pressed ? new Vector2(0f, -3f) : Vector2.zero;
    }
}
