using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(CanvasRenderer))]
public sealed class ArrowBoard : MaskableGraphic, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
{
    private enum Motion { Ready, Departing, Blocked, Gone }

    private sealed class ArrowState
    {
        public Motion Motion;
        public float Elapsed;
        public float Duration;
        public float Travel;
        public float Pulse;
        public int Steps;
        public int Blocker;
    }

    private static readonly Color[] ArrowColors =
    {
        new Color32(26, 117, 107, 255), new Color32(47, 74, 154, 255),
        new Color32(170, 72, 83, 255), new Color32(104, 76, 143, 255)
    };

    private static readonly Color Impact = new Color32(194, 64, 53, 255);
    private static readonly Color Navy = new Color32(39, 56, 92, 255);
    private static readonly Color HintBlue = new Color32(29, 112, 217, 255);
    private ArrowLevel level;
    private ArrowState[] arrows = Array.Empty<ArrowState>();
    private int[] occupied;
    private float entrance;
    private int readyCount;
    private int departures;
    private int blocked = -1;
    private int pressed = -1;
    private int pressedPointer;
    private int tapped = -1;
    private int suggested = -1;
    private float hintTime;
    private Rect gridRect;
    private float spacing;

    internal bool InputEnabled { get; set; }
    internal bool UsePreviewColors { get; set; }
    internal bool GridVisible { get; private set; }
    internal bool HasHint => hintTime > 0f;
    internal int Remaining => readyCount;
    internal Action<int> Released;
    internal Action Hit;
    internal Action Finished;

    protected override void OnDisable()
    {
        pressed = tapped = -1;
        base.OnDisable();
    }

    internal void Load(ArrowLevel layout)
    {
        level = layout;
        occupied = level.CreateOccupancy();
        arrows = new ArrowState[level.Paths.Length];
        for (int i = 0; i < arrows.Length; i++)
            arrows[i] = new ArrowState();

        readyCount = arrows.Length;
        departures = 0;
        blocked = pressed = tapped = suggested = -1;
        hintTime = 0f;
        entrance = 0f;
        SetVerticesDirty();
    }

    internal void SetGridVisible(bool visible)
    {
        GridVisible = visible;
        SetVerticesDirty();
    }

    internal bool ShowHint()
    {
        if (!InputEnabled || blocked >= 0 || level == null)
            return false;

        for (int i = 0; i < arrows.Length; i++)
        {
            if (arrows[i].Motion != Motion.Ready || level.FindBlocker(level.Paths[i], occupied, out _) >= 0)
                continue;

            suggested = i;
            hintTime = 2.6f;
            SetVerticesDirty();
            return true;
        }

        return false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left || pressed >= 0)
            return;

        tapped = -1;
        if (!InputEnabled || blocked >= 0)
            return;

        pressed = Pick(eventData);
        pressedPointer = eventData.pointerId;
        SetVerticesDirty();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (pressed < 0 || pressedPointer != eventData.pointerId)
            return;

        tapped = Pick(eventData) == pressed ? pressed : -1;
        pressed = -1;
        SetVerticesDirty();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && pressedPointer == eventData.pointerId && tapped >= 0)
        {
            TryMove(tapped);
            tapped = -1;
        }
    }

    private int Pick(PointerEventData eventData)
    {
        if (level == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
            rectTransform, eventData.position, eventData.pressEventCamera, out Vector2 local))
            return -1;

        FitGrid();
        if (spacing <= 0f)
            return -1;

        Vector2 point = (local - gridRect.min) / spacing;
        float nearest = 0.44f * 0.44f;
        int selection = -1;
        for (int i = 0; i < arrows.Length; i++)
        {
            if (arrows[i].Motion != Motion.Ready)
                continue;

            ArrowPath path = level.Paths[i];
            Vector2 head = ToVector(path.Head);
            float distance = SegmentDistanceSquared(point, head, head + ToVector(path.Direction) * 0.33f);
            for (int j = 1; j < path.Cells.Length; j++)
                distance = Mathf.Min(distance, SegmentDistanceSquared(point, ToVector(path.Cells[j - 1]), ToVector(path.Cells[j])));

            if (distance >= nearest)
                continue;

            nearest = distance;
            selection = i;
        }

        return selection;
    }

    private static float SegmentDistanceSquared(Vector2 point, Vector2 start, Vector2 end)
    {
        Vector2 segment = end - start;
        float fraction = Mathf.Clamp01(Vector2.Dot(point - start, segment) / segment.sqrMagnitude);
        return (point - start - segment * fraction).sqrMagnitude;
    }

    internal bool TryMove(int index)
    {
        if (!InputEnabled || blocked >= 0 || index < 0 || index >= arrows.Length || arrows[index].Motion != Motion.Ready)
            return false;

        ArrowState arrow = arrows[index];
        ArrowPath path = level.Paths[index];
        hintTime = 0f;
        suggested = -1;
        arrow.Blocker = level.FindBlocker(path, occupied, out arrow.Steps);
        arrow.Elapsed = 0f;
        if (arrow.Blocker >= 0)
        {
            blocked = index;
            arrow.Motion = Motion.Blocked;
            arrow.Duration = Mathf.Clamp(0.095f + 0.028f * arrow.Steps, 0.12f, 0.23f);
        }
        else
        {
            arrow.Motion = Motion.Departing;
            arrow.Duration = Mathf.Clamp(0.22f + 0.029f * (arrow.Steps + path.Cells.Length - 1), 0.31f, 0.80f);
            level.Release(index, occupied);
            departures++;
            Released?.Invoke(--readyCount);
        }

        SetVerticesDirty();
        return true;
    }

    private void Update()
    {
        if (level == null)
            return;

        float delta = Time.unscaledDeltaTime;
        bool redraw = entrance < 0.26f;
        entrance = Mathf.Min(entrance + delta, 0.26f);
        if (hintTime > 0f)
        {
            hintTime = Mathf.Max(0f, hintTime - delta);
            redraw = true;
        }

        for (int i = 0; i < arrows.Length; i++)
        {
            ArrowState arrow = arrows[i];
            if (arrow.Pulse > 0f)
            {
                arrow.Pulse = Mathf.Max(0f, arrow.Pulse - delta / 0.25f);
                redraw = true;
            }

            if (arrow.Motion == Motion.Departing)
            {
                arrow.Elapsed += delta;
                float t = Mathf.Clamp01(arrow.Elapsed / arrow.Duration);
                arrow.Travel = t * t * (2f - t) * (arrow.Steps + level.Paths[i].Cells.Length + 0.2f);
                redraw = true;
                if (t >= 1f)
                {
                    arrow.Motion = Motion.Gone;
                    if (--departures == 0 && readyCount == 0)
                        Finished?.Invoke();
                }
            }
            else if (arrow.Motion == Motion.Blocked)
            {
                AdvanceImpact(arrow, delta);
                redraw = true;
            }
        }

        if (redraw)
            SetVerticesDirty();
    }

    private void AdvanceImpact(ArrowState arrow, float delta)
    {
        float bump = arrow.Steps - 0.48f;
        float previous = arrow.Elapsed;
        arrow.Elapsed += delta;
        if (arrow.Elapsed < arrow.Duration)
        {
            float t = arrow.Elapsed / arrow.Duration;
            arrow.Travel = bump * t * t;
            return;
        }

        if (previous < arrow.Duration)
        {
            arrows[arrow.Blocker].Pulse = 1f;
            Hit?.Invoke();
        }

        float rebound = Mathf.Clamp01((arrow.Elapsed - arrow.Duration) / 0.29f);
        arrow.Travel = bump * Mathf.Pow(1f - rebound, 3f);
        if (rebound >= 1f)
        {
            arrow.Motion = Motion.Ready;
            blocked = -1;
        }
    }

    private void FitGrid()
    {
        Rect rect = rectTransform.rect;
        spacing = Mathf.Min((rect.width - 38f) / (level.Width - 1), (rect.height - 38f) / (level.Height - 1));
        spacing = Mathf.Min(spacing, 74f);
        Vector2 size = new Vector2(level.Width - 1, level.Height - 1) * spacing;
        gridRect = new Rect(rect.center - size * 0.5f, size);
    }

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear();
        if (level == null)
            return;

        FitGrid();
        if (spacing <= 0f)
            return;

        if (GridVisible)
        {
            Color dot = new Color32(184, 199, 228, 255);
            float size = Mathf.Clamp(spacing * 0.042f, 1.05f, 1.75f);
            for (int y = 0; y < level.Height; y++)
            {
                for (int x = 0; x < level.Width; x++)
                    Disc(mesh, Position(new Vector2(x, y)), size, dot, 6);
            }
        }

        for (int i = 0; i < arrows.Length; i++)
        {
            if (arrows[i].Motion == Motion.Ready)
                DrawArrow(mesh, i);
        }

        for (int i = 0; i < arrows.Length; i++)
        {
            if (arrows[i].Motion == Motion.Departing || arrows[i].Motion == Motion.Blocked)
                DrawArrow(mesh, i);
        }
    }

    private void DrawArrow(VertexHelper mesh, int index)
    {
        ArrowState state = arrows[index];
        ArrowPath path = level.Paths[index];
        float length = path.Cells.Length - 1;
        Vector2 dir = ToVector(path.Direction);
        Vector2 normal = new Vector2(-dir.y, dir.x);
        Vector2 head = Position(ToVector(path.Head) + dir * state.Travel);
        float emphasis = index == suggested ? Mathf.Clamp01(hintTime * 5f) : 0f;
        float stroke = UsePreviewColors ? 0.084f : 0.058f;
        float radius = Mathf.Max(1.35f, spacing * (stroke + (pressed == index ? 0.025f : 0f) + emphasis * 0.022f));
        Color ink = UsePreviewColors ? ArrowColors[path.ColorIndex] : Navy;
        ink = Color.Lerp(ink, HintBlue, emphasis);
        ink = Color.Lerp(ink, Impact, state.Pulse * 0.72f);
        ink.a = Mathf.SmoothStep(0f, 1f, (entrance - index % 8 * 0.009f) / 0.17f);

        if (state.Motion == Motion.Departing)
        {
            float beyond = state.Travel - state.Steps - length + 0.8f;
            ink.a *= 1f - Mathf.Clamp01(beyond / 2f);
            Color wake = Color.Lerp(ink, Color.white, 0.35f);
            wake.a = ink.a * 0.20f;
            float streak = Mathf.Min(state.Travel, 1.65f) * spacing;
            Stroke(mesh, head - dir * streak, head, radius * 1.7f, wake);
        }
        else if (state.Motion == Motion.Blocked)
        {
            float impactTime = state.Elapsed - state.Duration;
            if (impactTime >= 0f)
            {
                float decay = Mathf.Clamp01(impactTime / 0.25f);
                ink = Color.Lerp(ink, Impact, 1f - decay);
                Vector2 contact = Position(ToVector(path.Head) + dir * (state.Steps - 0.24f));
                Color spark = Impact;
                spark.a = (1f - decay) * 0.74f;
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 angle = (dir + normal * (i * 1.3f)).normalized;
                    Vector2 start = contact + angle * spacing * (0.07f + decay * 0.30f);
                    Stroke(mesh, start, start + angle * spacing * 0.15f, radius * 0.38f, spark);
                }
            }
        }

        Vector2 tail = Position(PointOnTrack(path, state.Travel));
        Disc(mesh, tail, radius, ink, 9);
        Vector2 previous = tail;
        Vector2 lastDirection = dir;
        for (int i = Mathf.FloorToInt(state.Travel) + 1; i < path.Cells.Length; i++)
        {
            if (i == path.Cells.Length - 1 && state.Travel < 0.001f)
                break;

            if (i < path.Cells.Length - 1 &&
                (path.Cells[i] - path.Cells[i - 1]).Equals(path.Cells[i + 1] - path.Cells[i]))
                continue;

            Vector2 point = Position(ToVector(path.Cells[i]));
            Vector2 direction = (point - previous).normalized;
            Stroke(mesh, previous, point, radius, ink);
            if (i == path.Cells.Length - 1 || Vector2.Dot(direction, ToVector(path.Cells[i + 1] - path.Cells[i])) < 0.5f)
                Disc(mesh, point, radius, ink, 9);

            previous = point;
            lastDirection = direction;
        }

        // The shaft sits under a beveled arrowhead. At rest its final segment is always the exit direction.
        float shoulder = UsePreviewColors ? 0.27f : 0.18f;
        Vector2 neck = head - dir * spacing * 0.16f;
        if (Vector2.Dot(neck - previous, lastDirection) >= 0f)
            Stroke(mesh, previous, neck, radius, ink);

        Vector2 tip = head + dir * spacing * 0.26f;
        Vector2 left = neck + normal * spacing * shoulder;
        Vector2 right = neck - normal * spacing * shoulder;
        Vector2 notch = head - dir * spacing * 0.035f;
        Color bevel = Color.Lerp(ink, Color.white, 0.16f);
        bevel.a = ink.a;
        Triangle(mesh, tip, left, notch, bevel);
        Triangle(mesh, tip, notch, right, ink);
        Triangle(mesh, left, neck - normal * radius * 0.8f, notch, ink);
        Triangle(mesh, right, notch, neck + normal * radius * 0.8f, ink);
    }

    private static Vector2 PointOnTrack(ArrowPath path, float distance)
    {
        int segment = Mathf.FloorToInt(distance);
        int length = path.Cells.Length - 1;
        if (segment >= length)
            return ToVector(path.Head) + ToVector(path.Direction) * (distance - length);

        return Vector2.Lerp(ToVector(path.Cells[segment]), ToVector(path.Cells[segment + 1]), distance - segment);
    }

    private Vector2 Position(Vector2 point) => gridRect.min + point * spacing;
    private static Vector2 ToVector(GridCell cell) => new Vector2(cell.X, cell.Y);

    private static void Stroke(VertexHelper mesh, Vector2 start, Vector2 end, float radius, Color color)
    {
        Vector2 delta = end - start;
        if (delta.sqrMagnitude < 0.0001f)
            return;

        Vector2 side = new Vector2(-delta.y, delta.x).normalized * radius;
        int first = mesh.currentVertCount;
        mesh.AddVert(start - side, color, Vector2.zero);
        mesh.AddVert(start + side, color, Vector2.zero);
        mesh.AddVert(end + side, color, Vector2.zero);
        mesh.AddVert(end - side, color, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
        mesh.AddTriangle(first, first + 2, first + 3);
    }

    private static void Disc(VertexHelper mesh, Vector2 center, float radius, Color color, int segments)
    {
        int start = mesh.currentVertCount;
        mesh.AddVert(center, color, Vector2.zero);
        for (int i = 0; i < segments; i++)
        {
            float angle = i * (2f * Mathf.PI / segments);
            var offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            mesh.AddVert(center + offset, color, Vector2.zero);
            mesh.AddTriangle(start, start + 1 + i, start + 1 + (i + 1) % segments);
        }
    }

    private static void Triangle(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        int first = mesh.currentVertCount;
        mesh.AddVert(a, color, Vector2.zero);
        mesh.AddVert(b, color, Vector2.zero);
        mesh.AddVert(c, color, Vector2.zero);
        mesh.AddTriangle(first, first + 1, first + 2);
    }
}
