using UnityEngine;

[DefaultExecutionOrder(-100)]
public class SplitScreenManager : MonoBehaviour
{
 
    [Header("Cameras")]
    [SerializeField] private Camera player1Camera;
    [SerializeField] private Camera player2Camera;
 
    [Header("Player 2 only")]
    [Tooltip("Turned off in singleplayer: World 2")]
    [SerializeField] private GameObject[] player2Objects;
    
    public static SplitScreenManager Instance { get; private set; }
 
    private void Awake()
    {
        Instance = this;
        
        Apply(GameSettings.IsMultiplayer);
    }
 
    public void Apply(bool multiplayer)
    {
        foreach (var go in player2Objects)
            if (go) go.SetActive(multiplayer);
 
        if (multiplayer)
        { 
            player1Camera.rect = new Rect(0f, 0f, 0.5f, 1f);
            player2Camera.rect = new Rect(0.5f, 0f, 0.5f, 1f);
        }
        else
        {
            player1Camera.rect = new Rect(0f, 0f, 1f, 1f);
        }
 
        player2Camera.gameObject.SetActive(multiplayer);
 
        player1Camera.ResetAspect();
        if (multiplayer) player2Camera.ResetAspect();
    }
}