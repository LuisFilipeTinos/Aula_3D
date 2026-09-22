using UnityEngine;

public class CameraController : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 10f, -7f);
    public Vector3 targetOffset = new Vector3(0f, 1.5f, 0f); // ponto que a câmera mira (altura do peito/cabeça)
    public float distance = 10f;
    public float sensitivity = 0.1f;
    public float minPitch = 10f;
    public float maxPitch = 70f;

    PlayerControls controls;
    float yaw;
    float pitch = 40f;

    void Awake()
    {
        controls = new PlayerControls();
    }
    void OnEnable() { 
        controls.Enable(); 
    }
    
    void OnDisable() { 
        controls.Disable(); 
    }
    void Start()
    {
        yaw = transform.eulerAngles.y;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    void LateUpdate()
    {
        Vector2 look = controls.Movement.CameraLook.ReadValue<Vector2>();

        yaw += look.x * sensitivity;
        pitch -= look.y * sensitivity;
        pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

        Quaternion rot = Quaternion.Euler(pitch, yaw, 0f);
        Vector3 pivot = target.position + targetOffset;

        transform.rotation = rot;
        transform.position = pivot - rot * Vector3.forward * distance;
    }
}