using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class MapControl : MonoBehaviour
{
    public string MapSelect_ = null;
    public Transform target;
    public MapNameSelect mapNameSelect;
    public readGalaxiesMap _read_map;
    public Animator animator_;
    public float distance = 100.0f;
    public float sensitivity = 5.0f;
    public float verticalMin = -40f;
    public float verticalMax = 80f;
    public float minDistance = 30.0f;
    public float maxDistance = 700.0f;
    public float zoomSpeed = 10.0f;
    public float zoomSpeedMultiplier = 2f;
    public float moveSpeed = 300.0f;
    public float moveSpeedAuto = 10.0f;


    private float currentYaw = 0.0f;
    private float currentPitch = 0.0f;
    public bool isLockMove = false;

    private GameObject ClickerObjInstan = null;

    public Camera camera_;

    private void Start()
    {
        camera_ = GetComponent<Camera>();
        // Fallback: the scene lost its 'target' object; make one so the camera has something to orbit.
        if (target == null) target = new GameObject("target").transform;
    }

    void Update()
    {
        Keyboard kb = Keyboard.current;
        Mouse mouse = Mouse.current;
        if (kb == null || mouse == null) return;

        bool isRotating = mouse.rightButton.isPressed;

        if (isRotating)
        {
            // 0.1 matches the old "Mouse X/Y" axis scale, so sensitivity keeps its feel.
            Vector2 delta = mouse.delta.ReadValue() * 0.1f;
            float mouseX = delta.x * sensitivity;
            float mouseY = delta.y * sensitivity;

            currentYaw += mouseX;
            currentPitch -= mouseY;
            currentPitch = Mathf.Clamp(currentPitch, verticalMin, verticalMax);
        }

        // One wheel notch = 0.1, like the old "Mouse ScrollWheel" axis (raw value is 120 or 1 depending on platform).
        float scroll = Mathf.Clamp(mouse.scroll.ReadValue().y, -1f, 1f) * 0.1f;

        // Calculate zoom speed adjustment
        float adjustedZoomSpeed = zoomSpeed * (1.0f + (distance - minDistance) * zoomSpeedMultiplier);

        // Gradual zoom in or out
        distance -= scroll * adjustedZoomSpeed;
        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        Quaternion rotation = Quaternion.Euler(currentPitch, currentYaw, 0);
        Vector3 direction = rotation * Vector3.back * distance;

        transform.position = target.position + direction;
        transform.LookAt(target);

        if (!isLockMove)
        {
            MoveMarker(kb);
        }
        else
        {
            MarkerMoveAutoCheck(ClickerObjInstan.transform.position);

        }



        if(kb.fKey.wasPressedThisFrame && ClickerObjInstan != null && _read_map._MapOpen)
        {
            ReadMapInside();
        }

        CheckForObjectClick(mouse);
        if (animator_ != null) animator_.SetBool("IsClose",isLockMove);
    }

    public void ReadMapInside()
    {
        _read_map.RemoveInsideGalaxies();
        _read_map.CreateInsideGalaxies(ClickerObjInstan.name);
        _read_map._MapOpen = false;
        // The system view spawns at InsideGoupGalaxies, so move the orbit point there.
        isLockMove = false;
        target.position = _read_map.InsideGoupGalaxies.transform.position;
    }

    void MoveMarker(Keyboard kb)
    {
        Vector3 forward = transform.forward;
        Vector3 right = transform.right;

        float moveX = (kb.dKey.isPressed || kb.rightArrowKey.isPressed ? 1f : 0f) - (kb.aKey.isPressed || kb.leftArrowKey.isPressed ? 1f : 0f);
        float moveZ = (kb.wKey.isPressed || kb.upArrowKey.isPressed ? 1f : 0f) - (kb.sKey.isPressed || kb.downArrowKey.isPressed ? 1f : 0f);
        float moveY = 0;

        if (kb.qKey.isPressed)
        {
            moveY += 0.7f;
        }
        else if (kb.eKey.isPressed)
        {
            moveY = -0.7f;
        }

        Vector3 movement = (forward * moveZ + right * moveX);
        movement.y = Mathf.Lerp(movement.y,moveY,Time.deltaTime * moveSpeed);

        Vector3 newPosition = target.transform.position + movement;

        newPosition.x = Mathf.Clamp(newPosition.x, -600, 600);
        newPosition.y = Mathf.Clamp(newPosition.y, -30, 30);
        newPosition.z = Mathf.Clamp(newPosition.z, -600, 600);

        target.transform.position = Vector3.Lerp(target.transform.position, newPosition,Time.deltaTime * moveSpeed);
    }

    void MarkerMoveAutoCheck(Vector3 MoveTo)
    {
        target.transform.position = Vector3.Lerp(target.transform.position,new Vector3(MoveTo.x, MoveTo.y - 1f, MoveTo.z),Time.deltaTime * moveSpeedAuto);
        if (Vector3.Distance(new Vector3(target.transform.position.x, MoveTo.y - 1f, target.transform.position.z), new Vector3(MoveTo.x, MoveTo.y - 1f, MoveTo.z)) < .1f)
        {
            isLockMove = false;
        }
    }


    void CheckForObjectClick(Mouse mouse)
    {
        if (mouse.leftButton.wasPressedThisFrame)
        {

            Ray ray = camera_.ScreenPointToRay(mouse.position.ReadValue());
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                GameObject clickedObject = hit.transform.gameObject;

                if (clickedObject.CompareTag("Glaxy"))
                {
                    if (MapSelect_ != clickedObject.name)
                    {
                        isLockMove = true;
                        ClickerObjInstan = clickedObject;
                        MapSelect_ = clickedObject.name;
                        if (mapNameSelect != null) mapNameSelect.positionOnMap_ = clickedObject.transform.position;

                        //Debug.Log("MapSelect_ set to: " + MapSelect_);
                    }
                }
            }
        }
    }
}
