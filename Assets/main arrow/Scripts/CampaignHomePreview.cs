using TMPro;
using UnityEngine;

[ExecuteAlways]
[RequireComponent(typeof(Canvas))]
public sealed class CampaignHomePreview : MonoBehaviour
{
    // Keep the preview optional in the scene without changing what players see at runtime.
    [SerializeField] private TMP_FontAsset font;
    [SerializeField] private Texture2D icon;

#if UNITY_EDITOR
    private RectTransform preview;
    private RectTransform safe;
    private RectTransform stage;
    private RectTransform controls;
    private CampaignWidgets ui;
    private Vector2 lastScreen;
    private Rect lastSafeArea;

    private void OnEnable()
    {
        UnityEditor.EditorApplication.playModeStateChanged += OnPlayModeChanged;
        UnityEditor.EditorApplication.delayCall += BuildPreview;
    }

    private void OnDisable()
    {
        UnityEditor.EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        UnityEditor.EditorApplication.delayCall -= BuildPreview;
        ClearPreview();
    }

    private void OnPlayModeChanged(UnityEditor.PlayModeStateChange state)
    {
        if (state == UnityEditor.PlayModeStateChange.ExitingEditMode)
            ClearPreview();
        else if (state == UnityEditor.PlayModeStateChange.EnteredEditMode)
            UnityEditor.EditorApplication.delayCall += BuildPreview;
    }

    private void BuildPreview()
    {
        if (this == null || !isActiveAndEnabled || !gameObject.scene.IsValid() ||
            UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode || preview != null)
            return;

        var root = new GameObject("Home preview (Edit mode)", typeof(RectTransform), typeof(Canvas))
        {
            layer = gameObject.layer,
            hideFlags = HideFlags.DontSave | HideFlags.NotEditable
        };
        root.transform.SetParent(transform, false);
        preview = (RectTransform)root.transform;
        CampaignWidgets.Stretch(preview);
        var canvas = root.GetComponent<Canvas>();
        canvas.overrideSorting = true;
        canvas.sortingOrder = 200;
        CampaignWidgets.Fill(preview, CampaignPalette.Background);

        ui = new CampaignWidgets(font);
        safe = CampaignWidgets.Node("Safe area", preview);
        CampaignWidgets.Stretch(safe);
        stage = CampaignWidgets.Center(safe, "Home layout", CampaignWidgets.Width, CampaignWidgets.Height);
        controls = CampaignHome.Build(stage, ui, icon, null);
        lastScreen = new Vector2(-1f, -1f);
        UpdateLayout();
        UnityEditor.EditorApplication.update += UpdateLayout;
    }

    private void UpdateLayout()
    {
        if (preview == null || Application.isPlaying)
            return;

        var size = new Vector2(UnityEngine.Device.Screen.width, UnityEngine.Device.Screen.height);
        Rect area = UnityEngine.Device.Screen.safeArea;
        if (size != lastScreen || area != lastSafeArea)
        {
            lastScreen = size;
            lastSafeArea = area;
            CampaignWidgets.SetSafeArea(safe, size, area);
        }

        float offset = -CampaignWidgets.FitStage(safe, stage) * 0.52f;
        if (controls.anchoredPosition.y != offset)
            controls.anchoredPosition = new Vector2(0f, offset);
    }

    private void ClearPreview()
    {
        UnityEditor.EditorApplication.update -= UpdateLayout;
        CampaignWidgets.Destroy(preview != null ? preview.gameObject : null);
        preview = null;
        ui?.Dispose();
        ui = null;
    }
#endif
}
