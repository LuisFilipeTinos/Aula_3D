using UnityEngine;

public class MenuController : MonoBehaviour
{
    [SerializeField] Animator loaderAnimator;
    public void BeginGame()
    {
        loaderAnimator.SetTrigger("Start");
    }

    public void ExitGame()
    {
        #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
        #else
            Application.Quit();
        #endif
    }
}
