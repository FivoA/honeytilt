using UnityEngine;

public static class GameSettings
{
    public static bool IsMultiplayer = true;
}
public class ModeSelectionButton : MonoBehaviour
{
    public void SetGameMode(string mode)
    {
        if (mode == "SinglePlayer")
        {
            GameSettings.IsMultiplayer = false;
        } else if (mode == "MultiPlayer")
        {
            GameSettings.IsMultiplayer = true;
        }
    }
}
