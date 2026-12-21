using UnityEngine;
using UnityEngine.UI;

public sealed class CampaignButton : Button
{
    internal RectTransform Label { private get; set; }

    protected override void DoStateTransition(SelectionState state, bool instant)
    {
        base.DoStateTransition(state, instant);
        if (Label != null)
            Label.anchoredPosition = state == SelectionState.Pressed ? new Vector2(0f, -3f) : Vector2.zero;
    }
}
