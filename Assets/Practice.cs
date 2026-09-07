// // using System.Collections.Generic;
// // using UnityEngine;

// // public class ArScript : MonoBehaviour
// // {
// //     public GameObject carObject;
// //     public GameObject parkingObject;
// //     public LineRenderer lineRenderer;

// //     public bool isReady = false;

// //     List<Vector2> pathPoints = new List<Vector2>();

// //     [SerializeField] private float moveSpeed;
// //     [SerializeField] private float rotationSpeed;

// //     private bool isMoving;
// //     private int currentPointIndex;
// //     private bool isDrawing = false;

// //     public bool IsMoving
// //     {
// //         get { return isMoving; }
// //     }

// //     void Update()
// //     {
// //         // ===== Start Drawing =====
// //         if (Input.GetMouseButton(0))
// //         {
// //             Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
// //             mousePos.z = 0;

// //             Collider2D hit = Physics2D.OverlapPoint(mousePos);

// //             if (hit != null && hit.gameObject == carObject && !isReady)
// //             {
// //                 isDrawing = true;
// //                 pathPoints.Clear();
// //                 lineRenderer.positionCount = 0;
// //             }
// //         }

      
// //         if (Input.GetMouseButton(0) && isDrawing)
// //         {
// //             Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
// //             mousePos.z = 0;

// //             if (pathPoints.Count == 0 ||
// //                 Vector2.Distance(mousePos, pathPoints[pathPoints.Count - 1]) > 0.1f)
// //             {
// //                 pathPoints.Add(mousePos);
// //                 lineRenderer.positionCount = pathPoints.Count;
// //                 lineRenderer.SetPosition(pathPoints.Count - 1, mousePos);
// //             }
// //         }

// //         // ===== Mouse Released =====
// //         if (Input.GetMouseButtonUp(0) && isDrawing)
// //         {
// //             Vector3 mousePos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
// //             mousePos.z = 0;

// //             Collider2D hit = Physics2D.OverlapPoint(mousePos);

// //             if (hit != null && hit.gameObject == parkingObject && pathPoints.Count > 1)
// //             {
// //                 isReady = true;
// //             }
// //             else
// //             {
// //                 ResetPath();
// //             }

// //             isDrawing = false;
// //         }

// //         // ===== Move Car =====
// //         if (isMoving && currentPointIndex < pathPoints.Count)
// //         {
// //             Vector2 target = pathPoints[currentPointIndex];
// //             Vector2 direction = (target - (Vector2)transform.position).normalized;

// //             transform.position = Vector2.MoveTowards(
// //                 transform.position,
// //                 target,
// //                 moveSpeed * Time.deltaTime
// //             );

// //             if (direction != Vector2.zero)
// //             {
// //                 float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg + 90;
// //                 Quaternion targetRotation = Quaternion.Euler(0, 0, angle);

// //                 transform.rotation = Quaternion.RotateTowards(
// //                     transform.rotation,
// //                     targetRotation,
// //                     rotationSpeed * Time.deltaTime
// //                 );
// //             }

// //             if (Vector2.Distance(transform.position, target) < 0.1f)
// //             {
// //                 currentPointIndex++;

// //                 if (currentPointIndex >= pathPoints.Count)
// //                 {
// //                     isMoving = false;
// //                     isReady = false;
// //                     ResetPath();
// //                 }
// //             }
// //         }
// //     }


// //     public void StartMoving()
// //     {
// //         if (isReady)
// //         {
// //             isMoving = true;
// //             currentPointIndex = 0;
// //         }
// //     }

// //     void ResetPath()
// //     {
// //         pathPoints.Clear();
// //         lineRenderer.positionCount = 0;
// //         isReady = false;
// //     }

// //     // ===== COLLISION GAME OVER =====
// // //     void OnCollisionEnter2D(Collision2D collision)
// // // {
// // //     if (collision.gameObject.CompareTag("Ar"))
// // //     {
// // //         GameManager.Instance.GameOver();
// // //     }
// // // }
// // }


// // using UnityEngine;
// // using System.Collections.Generic;

// // public class lineR : MonoBehaviour
// // {

// //     public GameObject point1;
// //      public GameObject point2;
// //      public GameObject point3;
// //       public GameObject point4;
      



// //     void Start()
// //     {
      
// //         LineRenderer lineRenderer = GetComponent<LineRenderer>();
        
       
// //         if (lineRenderer == null)
// //         {
// //             lineRenderer = gameObject.AddComponent<LineRenderer>();
// //         }
  
       
// //         lineRenderer.startColor = Color.red;
// //         lineRenderer.endColor = Color.green;

// //         lineRenderer.startWidth = 0.2f;
// //         lineRenderer.endWidth = 0.2f;
// //         lineRenderer.positionCount = 4;

// //         //  lineRenderer.SetPosition(0, new Vector3(0, 0, 0));
// //         //  lineRenderer.SetPosition(1, new Vector3(0, 1, 0));
// //         //  lineRenderer.SetPosition(2, new Vector3(1, 0, 0));
// //         //  lineRenderer.SetPosition(3, new Vector3(1, 1, 0));

// //           List<GameObject> pathPoints = new List<GameObject>();
// //          pathPoints.Add(point1);
// //          pathPoints.Add(point2);
// //          pathPoints.Add(point3);
// //          pathPoints.Add(point4);

// //         for (int i = 0; i < pathPoints.Count; i++)
// //         {
// //             lineRenderer.SetPosition(i, pathPoints[i].transform.position);
// //         }
       

// //     }
// // }







// using UnityEngine;
// using System.Collections.Generic;

// public class lineR : MonoBehaviour
// {
//     public GameObject point1;
//     public GameObject point2;
//     public GameObject point3;
//     public GameObject point4;
//      public GameObject point5;
//       public GameObject point6;
//        public GameObject point7;
//         public GameObject point8;
//          public GameObject point9;
//            public GameObject point10;
//              public GameObject point11;
//                public GameObject point12;
//                  public GameObject point13;
//                    public GameObject point14;
//                       public GameObject point15;
//                          public GameObject point16;
//                           public GameObject point17;
//                            public GameObject point18;
//                             public GameObject point19;
//                              public GameObject point20;

//     public float delayTime = 2.0f;

//  public float delayTimeA = 1.0f;
//  public float delayTimei = 3.0f;
//  public float delayTimej = 4.0f;
//     void Start()
//     {
//          LineRendraw();
     
//          Invoke("LineA", delayTimeA);
         
//           Invoke("Linef", delayTime);
//            Invoke("Linei", delayTimei);
//             Invoke("Linej", delayTimej);

//     }

    
//     void LineRendraw()
//     {
//         LineRenderer lineRenderer = GetComponent<LineRenderer>();

//         if (lineRenderer == null)
//         {
//             lineRenderer = gameObject.AddComponent<LineRenderer>();
//         }

//         lineRenderer.startColor = Color.red;
//         lineRenderer.endColor = Color.green;

//         lineRenderer.startWidth = 0.2f;
//         lineRenderer.endWidth = 0.2f;
//         lineRenderer.positionCount = 4;

//         List<GameObject> pathPoints = new List<GameObject>();
//         pathPoints.Add(point1);
//         pathPoints.Add(point2);
//         pathPoints.Add(point3);
//         pathPoints.Add(point4);
       

//         for (int i = 0; i < pathPoints.Count; i++)
//         {
      
//             lineRenderer.SetPosition(i, pathPoints[i].transform.position);
//         }
//     }

//     void LineA(){
//          LineRenderer lineRenderer = GetComponent<LineRenderer>();

//         if (lineRenderer == null)
//         {
//             lineRenderer = gameObject.AddComponent<LineRenderer>();
//         }

//         lineRenderer.startColor = Color.red;
//         lineRenderer.endColor = Color.green;

//         lineRenderer.startWidth = 0.2f;
//         lineRenderer.endWidth = 0.2f;
//         lineRenderer.positionCount = 5;

//         List<GameObject> pathPoints = new List<GameObject>();
//         pathPoints.Add(point5);
//         pathPoints.Add(point6);
//         pathPoints.Add(point7);
//         pathPoints.Add(point8);
//         pathPoints.Add(point9);

//         for (int i = 0; i < pathPoints.Count; i++)
//         {
           
//             lineRenderer.SetPosition(i, pathPoints[i].transform.position);
//         }
//     }


//     void Linef(){
//          LineRenderer lineRenderer = GetComponent<LineRenderer>();

//         if (lineRenderer == null)
//         {
//             lineRenderer = gameObject.AddComponent<LineRenderer>();
//         }

//         lineRenderer.startColor = Color.red;
//         lineRenderer.endColor = Color.green;

//         lineRenderer.startWidth = 0.2f;
//         lineRenderer.endWidth = 0.2f;
//         lineRenderer.positionCount = 5;

//         List<GameObject> pathPoints = new List<GameObject>();
//         pathPoints.Add(point10);
//         pathPoints.Add(point11);
//         pathPoints.Add(point12);
//         pathPoints.Add(point13);
//         pathPoints.Add(point14);
      
//         for (int i = 0; i < pathPoints.Count; i++)
//         {
           
//             lineRenderer.SetPosition(i, pathPoints[i].transform.position);
           
           
//         }
//         for (int i = 3; i < pathPoints.Count; i++)
//         {
          
//             lineRenderer.SetPosition(i, pathPoints[i].transform.position);
           
           
//         }

//     }







// void Linei(){
//          LineRenderer lineRenderer = GetComponent<LineRenderer>();

//         if (lineRenderer == null)
//         {
//             lineRenderer = gameObject.AddComponent<LineRenderer>();
//         }

//         lineRenderer.startColor = Color.red;
//         lineRenderer.endColor = Color.green;

//         lineRenderer.startWidth = 0.2f;
//         lineRenderer.endWidth = 0.2f;
//         lineRenderer.positionCount = 2;

//         List<GameObject> pathPoints = new List<GameObject>();
//         pathPoints.Add(point15);
//         pathPoints.Add(point16);
        
      
//         for (int i = 0; i < pathPoints.Count; i++)
//         {
           
//             lineRenderer.SetPosition(i, pathPoints[i].transform.position);
           
           
//         }
//         for (int i = 3; i < pathPoints.Count; i++)
//         {
          
//             lineRenderer.SetPosition(i, pathPoints[i].transform.position);
           
           
//         }

//     }
    
// void Linej(){
//          LineRenderer lineRenderer = GetComponent<LineRenderer>();

//         if (lineRenderer == null)
//         {
//             lineRenderer = gameObject.AddComponent<LineRenderer>();
//         }

//         lineRenderer.startColor = Color.red;
//         lineRenderer.endColor = Color.green;

//         lineRenderer.startWidth = 0.2f;
//         lineRenderer.endWidth = 0.2f;
//         lineRenderer.positionCount = 4;

//         List<GameObject> pathPoints = new List<GameObject>();
//         pathPoints.Add(point17);
//         pathPoints.Add(point18);
//         pathPoints.Add(point19);
//         pathPoints.Add(point20);
      
//         for (int i = 0; i < pathPoints.Count; i++)
//         {
           
//             lineRenderer.SetPosition(i, pathPoints[i].transform.position);
           
           
//         }
//         for (int i = 3; i < pathPoints.Count; i++)
//         {
          
//             lineRenderer.SetPosition(i, pathPoints[i].transform.position);
           
           
//         }

//     }


    

    
// }



