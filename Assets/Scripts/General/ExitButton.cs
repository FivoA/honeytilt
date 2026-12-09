using UnityEngine;

public class ExitButton : MonoBehaviour
{
    [SerializeField] private GameObject panelToClose;
    public void ClosePanel()
    {
        Time.timeScale = 1f;
        panelToClose.gameObject.SetActive(false);
    }
}
