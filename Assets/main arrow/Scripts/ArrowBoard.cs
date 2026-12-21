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

    private const float AccelerationTime = 0.11f;
    private static readonly Color Impact = CampaignPalette.Coral;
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
    internal bool IsPreview { get; set; }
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

    internal void Load(ArrowLevel layout, bool showImmediately = false)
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
        entrance = showImmediately ? 0.26f : 0f;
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
            level.Release(index, occupied);
            departures++;
            Released?.Invoke(--readyCount);
        }

        SetVerticesDirty();
        return true;
    }

    private void Update()
    {
        if (!Application.isPlaying || level == null)
            return;

        float delta = Time.unscaledDeltaTime;
        bool redraw = entrance < 0.26f;
        entrance = Mathf.Min(entrance + delta, 0.26f);
        if (hintTime > 0f)
        {
            hintTime = Mathf.Max(0f, hintTime - delta);
            redraw = true;
        }

        Rect viewport = default;
        float flightSpeed = 0f;
        if (departures > 0)
        {
            FitGrid();
            if (spacing > 0f)
            {
                viewport = ScreenBoundsInBoard();
                flightSpeed = Mathf.Max(viewport.width, viewport.height) * 1.75f / spacing;
            }
        }

        for (int i = 0; i < arrows.Length; i++)
        {
            ArrowState arrow = arrows[i];
            if (arrow.Pulse > 0f)
            {
                arrow.Pulse = Mathf.Max(0f, arrow.Pulse - delta / 0.25f);
                redraw = true;
            }

            if (arrow.Motion == Motion.Departing && flightSpeed > 0f)
            {
                float previous = FlightDistance(arrow.Elapsed);
                arrow.Elapsed += delta;
                arrow.Travel += (FlightDistance(arrow.Elapsed) - previous) * flightSpeed;
                redraw = true;
                if (arrow.Travel >= TravelPastViewport(level.Paths[i], viewport))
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

    private Rect ScreenBoundsInBoard()
    {
        if (canvas == null || !(canvas.rootCanvas.transform is RectTransform viewport))
            return rectTransform.rect;

        Vector2 min = rectTransform.InverseTransformPoint(viewport.TransformPoint(viewport.rect.min));
        Vector2 max = rectTransform.InverseTransformPoint(viewport.TransformPoint(viewport.rect.max));
        return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
    }

    private float TravelPastViewport(ArrowPath path, Rect viewport)
    {
        Vector2 head = Position(ToVector(path.Head));
        GridCell direction = path.Direction;
        float edge = direction.X > 0 ? viewport.xMax - head.x : direction.X < 0 ? head.x - viewport.xMin :
            direction.Y > 0 ? viewport.yMax - head.y : head.y - viewport.yMin;
        return path.Cells.Length - 1 + (Mathf.Max(0f, edge) + 4f) / spacing;
    }

    private static float FlightDistance(float time) => time < AccelerationTime
        ? time * time / (2f * AccelerationTime)
        : time - AccelerationTime * 0.5f;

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
            Color dot = CampaignPalette.Grid;
            float size = Mathf.Clamp(spacing * 0.042f, 1.05f, 1.75f);
            for (int y = 0; y < level.Height; y++)
            {
                for (int x = 0; x < level.Width; x++)
                {
                    if (level.InOutline(x, y))
                        Disc(mesh, Position(new Vector2(x, y)), size, dot, 6);
                }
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
        Vector2 dir = ToVector(path.Direction);
        Vector2 normal = new Vector2(-dir.y, dir.x);
        Vector2 head = Position(ToVector(path.Head) + dir * state.Travel);
        float emphasis = index == suggested ? Mathf.Clamp01(hintTime * 5f) : 0f;
        float stroke = IsPreview ? 0.079f : 0.063f;
        float radius = Mathf.Max(1.35f, spacing * (stroke + (pressed == index ? 0.025f : 0f) + emphasis * 0.022f));
        Color ink = (path.ColorIndex & 1) == 0 ? CampaignPalette.Sky : CampaignPalette.Moss;
        ink = Color.Lerp(ink, CampaignPalette.Amber, emphasis);
        ink = Color.Lerp(ink, Impact, state.Pulse * 0.72f);
        ink.a = Mathf.SmoothStep(0f, 1f, (entrance - index % 8 * 0.009f) / 0.17f);

        if (state.Motion == Motion.Departing)
        {
            Color wake = Color.Lerp(ink, CampaignPalette.White, 0.30f);
            wake.a = ink.a * 0.20f;
            float streak = Mathf.Min(state.Travel, 2.3f) * spacing;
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

        Color rim = CampaignPalette.Wall;
        rim.a = ink.a;
        float shoulder = IsPreview ? 0.28f : 0.23f;
        Vector2 neck = head - dir * spacing * 0.17f;
        DrawShaft(mesh, path, state.Travel, dir, neck, radius + Mathf.Max(0.45f, spacing * 0.012f), rim);
        DrawShaft(mesh, path, state.Travel, dir, neck, radius, ink);

        Vector2 tip = head + dir * spacing * 0.30f;
        Vector2 left = neck + normal * spacing * shoulder;
        Vector2 right = neck - normal * spacing * shoulder;
        Triangle(mesh, tip + dir * spacing * 0.034f, left + normal * spacing * 0.025f,
            right - normal * spacing * 0.025f, rim);
        Triangle(mesh, tip, left, right, ink);

        Color symbol = CampaignPalette.White;
        symbol.a = ink.a;
        Vector2 center = (tip + left + right) / 3f;
        Triangle(mesh, Vector2.Lerp(center, tip, 0.48f), Vector2.Lerp(center, left, 0.48f),
            Vector2.Lerp(center, right, 0.48f), symbol);
    }

    private void DrawShaft(VertexHelper mesh, ArrowPath path, float travel, Vector2 dir, Vector2 neck, float radius, Color ink)
    {
        Vector2 tail = Position(PointOnTrack(path, travel));
        Disc(mesh, tail, radius, ink, 9);
        Vector2 previous = tail;
        Vector2 lastDirection = dir;
        for (int i = Mathf.FloorToInt(travel) + 1; i < path.Cells.Length; i++)
        {
            if (i == path.Cells.Length - 1 && travel < 0.001f)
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

        if (Vector2.Dot(neck - previous, lastDirection) >= 0f)
            Stroke(mesh, previous, neck, radius, ink);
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
