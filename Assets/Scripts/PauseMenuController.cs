using UnityEngine;
using UnityEngine.InputSystem;

public class PauseMenuController : MonoBehaviour
{
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private CameraController cameraController; 
    private PlayerControls pauseAction; // ação ligada ao <Keyboard>/escape

    public bool Paused { get; private set; }

    void Awake()
    {
        pauseAction = new PlayerControls();
        pausePanel.SetActive(false);
    }

    void OnEnable()
    {
        pauseAction.UI.Enable();
        pauseAction.UI.Pause.performed += OnPressPause;
    }

    void OnDisable()
    {
        pauseAction.UI.Pause.performed -= OnPressPause;
    }

    void OnPressPause(InputAction.CallbackContext context)
    {
        if (Paused)
        {
            Continue();
        }
        else
        {
            Pause();
        }
    }

    public void Pause()
    {
        Paused = true;
        Time.timeScale = 0f;
        pausePanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        cameraController.sensitivity = 0;
    }

    public void Continue()
    {
        Paused = false;
        Time.timeScale = 1f;
        pausePanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        cameraController.sensitivity = 0.1f;
    }
}
