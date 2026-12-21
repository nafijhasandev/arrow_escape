using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System.Collections;
using System.Collections.Generic;

[ExecuteAlways]
public class UIArrowPuzzle : MonoBehaviour, IPointerClickHandler
{
    public static List<UIArrowPuzzle> allActiveArrows = new List<UIArrowPuzzle>();

    public enum MoveDirection { Up, Down, Left, Right }

    [Header("Direction Settings")]
    public MoveDirection moveDirection = MoveDirection.Up;

   
    public float moveSpeed = 12f;

    [Header("Color Settings")]
    
    public Color normalColor = Color.black;

    [Tooltip("বাধা পেলে অ্যারো ও লাইনের রঙ")]
    public Color blockedColor = new Color(0.95f, 0.25f, 0.22f, 1f);

    
    public float lineWidth = 0.25f;

   
    public float lineClickWidth = 70f;

    [Header("Path Settings")]
    public List<RectTransform> waypoints;
    public LineRenderer lineRenderer;

    private RectTransform arrowRect;
    private Image arrowImage;
    private Camera mainCam;
    private MaterialPropertyBlock lineProperties;
    private static readonly int LineColorProperty = Shader.PropertyToID("_Color");

    private bool isMoving = false;
    private bool isBlockedSequence = false;
    [HideInInspector] public bool isClearing = false;

    private float totalPathLength = 0f;
    private float distanceTraveled = 0f;
    private float[] segmentLengths;
    private float[] cumulativeDistances;
    private Vector3 exitVector;

    private List<GameObject> clickProxies = new List<GameObject>();

    public class InternalLineProxy : MonoBehaviour, IPointerClickHandler
    {
        public System.Action onClick;
        public void OnPointerClick(PointerEventData eventData) => onClick?.Invoke();
    }

    void OnEnable()
    {
        allActiveArrows.RemoveAll(a => a == null);
        if (!allActiveArrows.Contains(this))
            allActiveArrows.Add(this);
    }

    void OnDisable()
    {
        allActiveArrows.Remove(this);
    }

    void Awake()
    {
        arrowRect = GetComponent<RectTransform>();
        arrowImage = GetComponent<Image>();
        mainCam = Camera.main;

       
        if (lineRenderer == null)
        {
            lineRenderer = GetComponent<LineRenderer>();
            if (lineRenderer == null) lineRenderer = GetComponentInChildren<LineRenderer>();
        }
    }

    void Start()
    {
        SetupArrowPuzzle(Application.IsPlaying(gameObject));

        if (Application.isPlaying)
        {
            CreateLineClickColliders();
        }
    }

    void OnValidate()
    {
        if (arrowRect == null) arrowRect = GetComponent<RectTransform>();
        if (arrowImage == null) arrowImage = GetComponent<Image>();
        if (lineRenderer == null) lineRenderer = GetComponent<LineRenderer>();
        if (mainCam == null) mainCam = Camera.main;
        SetupArrowPuzzle(false);
    }

    void SetupArrowPuzzle(bool updateMaterial)
    {
        if (waypoints == null || waypoints.Count < 2 || arrowRect == null) return;

        if (lineRenderer != null)
        {
            lineRenderer.useWorldSpace = true;
            lineRenderer.startWidth = lineWidth;
            lineRenderer.endWidth = lineWidth;
            lineRenderer.numCornerVertices = 5;
            lineRenderer.numCapVertices = 5;

            Canvas canvas = GetComponentInParent<Canvas>();
            if (canvas != null)
            {
                lineRenderer.sortingLayerID = canvas.sortingLayerID;
                lineRenderer.sortingOrder = canvas.sortingOrder + 2;
            }
        }

        SetupDirectionAndRotation();
        InitializeTrack();
        SetArrowColor(normalColor, updateMaterial);
    }

    void SetupDirectionAndRotation()
    {
        switch (moveDirection)
        {
            case MoveDirection.Up:
                exitVector = Vector3.up;
                arrowRect.rotation = Quaternion.Euler(0, 0, 0);
                break;
            case MoveDirection.Right:
                exitVector = Vector3.right;
                arrowRect.rotation = Quaternion.Euler(0, 0, -90);
                break;
            case MoveDirection.Down:
                exitVector = Vector3.down;
                arrowRect.rotation = Quaternion.Euler(0, 0, 180);
                break;
            case MoveDirection.Left:
                exitVector = Vector3.left;
                arrowRect.rotation = Quaternion.Euler(0, 0, 90);
                break;
        }
    }

    void InitializeTrack()
    {
        int count = waypoints.Count;
        for (int i = 0; i < count; i++)
        {
            if (waypoints[i] == null) return;
        }

        segmentLengths = new float[count - 1];
        cumulativeDistances = new float[count];
        cumulativeDistances[0] = 0f;

        for (int i = 0; i < count - 1; i++)
        {
            segmentLengths[i] = Vector3.Distance(waypoints[i].position, waypoints[i + 1].position);
            cumulativeDistances[i + 1] = cumulativeDistances[i] + segmentLengths[i];
        }

        totalPathLength = cumulativeDistances[count - 1];

        if (!isMoving && !isBlockedSequence)
        {
            arrowRect.position = waypoints[count - 1].position;
            UpdateSnakeLine(0f);
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        StartMovement();
    }

    public void StartMovement()
    {
        if (LifeManager.Instance != null && LifeManager.Instance.isGameOver) return;
        if (isMoving || isBlockedSequence || !Application.isPlaying || waypoints == null || waypoints.Count < 2) return;

        ClearClickProxies();

        if (CheckIfBlocked(out float hitDistance))
        {
            StartCoroutine(BlockedRoutine(hitDistance));
        }
        else
        {
            isMoving = true;
            isClearing = true;
        }
    }

    bool CheckIfBlocked(out float hitDistance)
    {
        hitDistance = float.MaxValue;
        bool blocked = false;

        if (waypoints == null || waypoints.Count == 0 || waypoints[waypoints.Count - 1] == null)
            return false;

        Vector2 rayOrigin = waypoints[waypoints.Count - 1].position;
        Vector2 rayDir = exitVector.normalized;

        float gridStep = (segmentLengths != null && segmentLengths.Length > 0 && segmentLengths[0] > 0.001f)
                         ? segmentLengths[0] : 0.4f;

        float minDetectDist = gridStep * 0.15f;
        float maxDetectDist = gridStep * 20f;

      
        allActiveArrows.RemoveAll(a => a == null);

        foreach (var other in allActiveArrows)
        {
            if (other == null || other == this || other.isClearing || !other.gameObject.activeInHierarchy) continue;
            if (other.waypoints == null) continue;

            for (int i = 0; i < other.waypoints.Count - 1; i++)
            {
                if (other.waypoints[i] == null || other.waypoints[i + 1] == null) continue;

                Vector2 segA = other.waypoints[i].position;
                Vector2 segB = other.waypoints[i + 1].position;

                if (RaySegmentIntersection(rayOrigin, rayDir, segA, segB, minDetectDist, out float d))
                {
                    if (d < hitDistance && d < maxDetectDist)
                    {
                        hitDistance = d;
                        blocked = true;
                    }
                }
            }

            for (int i = 0; i < other.waypoints.Count; i++)
            {
                if (other.waypoints[i] == null) continue;

                Vector2 pt = other.waypoints[i].position;
                Vector2 toPt = pt - rayOrigin;
                float proj = Vector2.Dot(toPt, rayDir);

                if (proj > minDetectDist && proj < hitDistance && proj < maxDetectDist)
                {
                    float perpDist = (toPt - proj * rayDir).magnitude;
                    if (perpDist < gridStep * 0.35f)
                    {
                        hitDistance = proj;
                        blocked = true;
                    }
                }
            }
        }

        return blocked;
    }

    bool RaySegmentIntersection(Vector2 rayOrigin, Vector2 rayDir, Vector2 segA, Vector2 segB, float minDist, out float dist)
    {
        dist = float.MaxValue;
        Vector2 segDir = segB - segA;
        float cross = rayDir.x * segDir.y - rayDir.y * segDir.x;

        if (Mathf.Abs(cross) < 0.0001f)
        {
            Vector2 diff = segA - rayOrigin;
            float perp = Mathf.Abs(rayDir.x * diff.y - rayDir.y * diff.x);
            if (perp < 0.05f)
            {
                float tA = Vector2.Dot(segA - rayOrigin, rayDir);
                float tB = Vector2.Dot(segB - rayOrigin, rayDir);
                float tMin = Mathf.Min(tA, tB);
                if (tMin > minDist)
                {
                    dist = tMin;
                    return true;
                }
            }
            return false;
        }

        Vector2 dOrigin = segA - rayOrigin;
        float t = (dOrigin.x * segDir.y - dOrigin.y * segDir.x) / cross;
        float u = (dOrigin.x * rayDir.y - dOrigin.y * rayDir.x) / cross;

        if (t > minDist && u >= -0.05f && u <= 1.05f)
        {
            dist = t;
            return true;
        }
        return false;
    }

    IEnumerator BlockedRoutine(float hitDist)
    {
        isBlockedSequence = true;

        float gridStep = (segmentLengths != null && segmentLengths.Length > 0 && segmentLengths[0] > 0.001f)
                         ? segmentLengths[0] : 0.4f;

        float targetBump = Mathf.Clamp(hitDist - (gridStep * 0.4f), gridStep * 0.15f, gridStep * 0.55f);

        float bumpDuration = 0.12f;
        float elapsed = 0f;
        while (elapsed < bumpDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / bumpDuration);
            distanceTraveled = Mathf.Lerp(0f, targetBump, Mathf.Sin(progress * Mathf.PI * 0.5f));

            Vector3 headPos = waypoints[waypoints.Count - 1].position + (exitVector * distanceTraveled);
            arrowRect.position = headPos;
            UpdateSnakeLine(distanceTraveled);
            yield return null;
        }

        if (LifeManager.Instance != null)
        {
            LifeManager.Instance.LoseLife();
        }

        SetArrowColor(blockedColor);

        Vector3 basePos = arrowRect.position;
        Vector3 perpDir = new Vector3(-exitVector.y, exitVector.x, 0f);
        float shakeDuration = 0.22f;
        elapsed = 0f;
        while (elapsed < shakeDuration)
        {
            elapsed += Time.deltaTime;
            float offset = Mathf.Sin(elapsed * 45f) * (gridStep * 0.12f);
            arrowRect.position = basePos + perpDir * offset;
            yield return null;
        }
        arrowRect.position = basePos;

        yield return new WaitForSeconds(0.04f);

        float returnDuration = 0.18f;
        elapsed = 0f;
        while (elapsed < returnDuration)
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / returnDuration);
            distanceTraveled = Mathf.Lerp(targetBump, 0f, Mathf.SmoothStep(0f, 1f, progress));

            Vector3 headPos = waypoints[waypoints.Count - 1].position + (exitVector * distanceTraveled);
            arrowRect.position = headPos;
            UpdateSnakeLine(distanceTraveled);
            yield return null;
        }

        distanceTraveled = 0f;
        SetArrowColor(normalColor);
        arrowRect.position = waypoints[waypoints.Count - 1].position;
        UpdateSnakeLine(0f);

        isBlockedSequence = false;

        if (LifeManager.Instance == null || !LifeManager.Instance.isGameOver)
        {
            CreateLineClickColliders();
        }
    }

    void SetArrowColor(Color col, bool updateMaterial = true)
    {
        if (arrowImage != null)
        {
            arrowImage.color = col;
        }

        if (lineRenderer != null)
        {
            lineRenderer.startColor = col;
            lineRenderer.endColor = col;

            if (updateMaterial && lineRenderer.sharedMaterial != null && lineRenderer.sharedMaterial.HasProperty(LineColorProperty))
            {
                lineProperties ??= new MaterialPropertyBlock();
                lineRenderer.GetPropertyBlock(lineProperties);
                lineProperties.SetColor(LineColorProperty, col);
                lineRenderer.SetPropertyBlock(lineProperties);
            }
        }
    }

    void Update()
    {
        if (!Application.isPlaying || !isMoving) return;

        distanceTraveled += moveSpeed * Time.deltaTime;

        Vector3 headPos = waypoints[waypoints.Count - 1].position + (exitVector * distanceTraveled);
        arrowRect.position = headPos;

        UpdateSnakeLine(distanceTraveled);
        CheckOffScreenAndDestroy();
    }

    void UpdateSnakeLine(float traveled)
    {
        if (lineRenderer == null || waypoints == null || waypoints.Count < 2) return;

        int count = waypoints.Count;
        List<Vector3> currentPoints = new List<Vector3>();

        if (traveled < totalPathLength)
        {
            Vector3 tailPos = GetPointAlongTrack(traveled);
            currentPoints.Add(tailPos);

            for (int i = 1; i < count - 1; i++)
            {
                if (cumulativeDistances[i] > traveled)
                {
                    currentPoints.Add(waypoints[i].position);
                }
            }

            if (traveled > 0.01f)
            {
                currentPoints.Add(waypoints[count - 1].position);
            }
        }
        else
        {
            float tailBeyond = traveled - totalPathLength;
            Vector3 tailPos = waypoints[count - 1].position + (exitVector * tailBeyond);
            currentPoints.Add(tailPos);
        }

        currentPoints.Add(arrowRect.position);

        lineRenderer.positionCount = currentPoints.Count;
        for (int i = 0; i < currentPoints.Count; i++)
        {
            Vector3 p = currentPoints[i];
            p.z = arrowRect.position.z - 0.5f;
            lineRenderer.SetPosition(i, p);
        }
    }

    Vector3 GetPointAlongTrack(float dist)
    {
        for (int i = 0; i < waypoints.Count - 1; i++)
        {
            if (dist <= cumulativeDistances[i + 1])
            {
                float segmentDist = dist - cumulativeDistances[i];
                float segLen = segmentLengths[i] > 0.0001f ? segmentLengths[i] : 0.0001f;
                float t = segmentDist / segLen;
                return Vector3.Lerp(waypoints[i].position, waypoints[i + 1].position, t);
            }
        }
        return waypoints[waypoints.Count - 1].position;
    }

    void CreateLineClickColliders()
    {
        ClearClickProxies();
        if (waypoints == null || waypoints.Count < 2 || arrowRect == null || arrowRect.parent == null) return;

        for (int i = 0; i < waypoints.Count - 1; i++)
        {
            if (waypoints[i] == null || waypoints[i + 1] == null) continue;

            GameObject proxy = new GameObject($"LineTouchProxy_{i}", typeof(RectTransform), typeof(Image));
            proxy.transform.SetParent(arrowRect.parent, false);

            RectTransform rt = proxy.GetComponent<RectTransform>();
            Vector2 localP1 = arrowRect.parent.InverseTransformPoint(waypoints[i].position);
            Vector2 localP2 = arrowRect.parent.InverseTransformPoint(waypoints[i + 1].position);

            Vector2 midPoint = (localP1 + localP2) * 0.5f;
            Vector2 dir = localP2 - localP1;
            float length = dir.magnitude;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;

            rt.anchoredPosition = midPoint;
            rt.sizeDelta = new Vector2(length, lineClickWidth);
            rt.localRotation = Quaternion.Euler(0, 0, angle);

            Image img = proxy.GetComponent<Image>();
            img.color = Color.clear;
            img.raycastTarget = true;

            InternalLineProxy proxyComp = proxy.AddComponent<InternalLineProxy>();
            proxyComp.onClick = StartMovement;

            clickProxies.Add(proxy);
        }
    }

    void ClearClickProxies()
    {
        if (clickProxies != null)
        {
            for (int i = 0; i < clickProxies.Count; i++)
            {
                if (clickProxies[i] != null) Destroy(clickProxies[i]);
            }
            clickProxies.Clear();
        }
    }

    void CheckOffScreenAndDestroy()
    {
        if (mainCam == null) mainCam = Camera.main;
        Vector3 screenPos = RectTransformUtility.WorldToScreenPoint(mainCam, arrowRect.position);

        if (distanceTraveled > totalPathLength)
        {
            if (screenPos.x < -80 || screenPos.x > Screen.width + 80 ||
                screenPos.y < -80 || screenPos.y > Screen.height + 80)
            {
                allActiveArrows.Remove(this);
                // 💥 LineRenderer আলাদাভাবে ডেস্ট্রয় না করে পুরো অবজেক্ট ক্লিনআপ করা
                Destroy(gameObject);
            }
        }
    }

    void OnDestroy()
    {
        allActiveArrows.Remove(this);
        ClearClickProxies();
    }
}
