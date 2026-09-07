// using UnityEngine;

// [RequireComponent(typeof(LineRenderer))]
// public class ArrowTrailController : MonoBehaviour
// {
//     private LineRenderer lineRenderer;
//     private RectTransform rectTransform;
//     private bool isDrawing = false;
//     private Vector2 startPosition;

//     void Awake()
//     {
//         lineRenderer = GetComponent<LineRenderer>();
//         rectTransform = GetComponent<RectTransform>();
//     }

//     void Start()
//     {
       
//         startPosition = rectTransform.anchoredPosition;
        
//         lineRenderer.positionCount = 2;
//         lineRenderer.useWorldSpace = false; 
//     }

//     public void StartDrawingTrail()
//     {
//         isDrawing = true;
//     }

//     void Update()
//     {
//         if (isDrawing)
//         {
        
//             lineRenderer.SetPosition(0, startPosition);
//             lineRenderer.SetPosition(1, rectTransform.anchoredPosition);
//         }
//     }
// }