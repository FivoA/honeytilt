using NetworkController;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameOverButtons : MonoBehaviour
{

    [SerializeField] private ControllerStateBuffer _controllerStateBuffer;
    public void LoadScene(string sceneName)
    {
        Time.timeScale = 1f;
        if (sceneName != "MainMenu")
        {
            _controllerStateBuffer.DisconnectControllers();
        }
        SceneManager.LoadScene(sceneName);
    }

}
