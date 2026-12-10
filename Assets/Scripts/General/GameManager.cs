using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    
    public enum Result { Player1, Player2, Tie, Nobody }
    
    [SerializeField] private HoneyPot player1HoneyPot;
    [SerializeField] private HoneyPot player2HoneyPot;

    [SerializeField] private HoneySimulation player1Honey;
    [SerializeField] private HoneySimulation player2Honey;
    
    
    [Header("Win screen")]
    [SerializeField] private GameObject winPanel;
    [SerializeField] private GameObject tutorialPanel;
    [SerializeField] private TMP_Text tutorialText;
    [SerializeField] private Image player1Image; 
    [SerializeField] private Image player2Image; 
    [SerializeField] private Sprite winSprite;
    [SerializeField] private Sprite loseSprite;
    [SerializeField] private float blurFadeTime = 0.5f;
    [SerializeField] private bool freezeGameOnWin = true;
    
    [SerializeField] private bool isTutorialLevel = false;

    [SerializeField] private GameObject player2HoneyText;
    
    private bool gameOver = false;
    private void Awake()
    {
        if(!isTutorialLevel)
            Time.timeScale = 1f;
        else
            Time.timeScale = 0f;

        if (!GameSettings.IsMultiplayer)
        {
            if (player2HoneyText)
            {
                player2HoneyText.SetActive(false);
            }
        }
    }

    void Start()
    {
        if (winPanel) winPanel.SetActive(false);
        if (tutorialPanel && isTutorialLevel)
        {
            tutorialPanel.SetActive(true);
            if (GameSettings.IsMultiplayer)
            {
                if(tutorialText)
                    tutorialText.text = "<size=150%><b>MULTIPLAYER</b></size>\n\n<size=120%><b>YOU ARE THE HONEY!</b></size>\n<b>Player 1</b>: Use WASD to move\n<b>Player 2</b>: Use arrow keys to move\n<b>AVOID THE OBSTACLES!</b>\nFind your way to the honey pot!";
            }
        }
        else
        {
            Debug.Log("Tutorial panel is missing!");
            Time.timeScale = 1f;
        }
    }

    private void Update()
    {
        if (gameOver) return;
        
        bool p1Out = player1Honey && player1Honey.IsEmpty;
        bool p2Out = !GameSettings.IsMultiplayer || (player2Honey && player2Honey.IsEmpty);
 
        if (p1Out && p2Out) OutOfHoney();

    }
    private void OutOfHoney()
    {
        if (!GameSettings.IsMultiplayer)
        {
            EndGame(Collected(player1HoneyPot) > 0 ? Result.Player1 : Result.Nobody);
            return;
        }
 
        CheckWinner();
    }
    private static int Collected(HoneyPot pot) => pot ? pot.Collected : 0;
    
    public void CheckWinner()
    {
        if (gameOver) return;
        
        if (!GameSettings.IsMultiplayer || !player2HoneyPot)
        {
            EndGame(Result.Player1);
            return;
        }
        
        int a = player1HoneyPot.Collected, b = player2HoneyPot.Collected;
        Result result = a > b ? Result.Player1 : b > a ? Result.Player2 : Result.Tie;
 
        EndGame(result);
    }
 
    void EndGame(Result result)
    {
        gameOver = true;
        
        player1Image.sprite = result == Result.Player1 ? winSprite
                : result == Result.Player2 ? loseSprite
                : winSprite;
        player1Image.preserveAspect = true;
        bool mp = GameSettings.IsMultiplayer;
        player2Image.gameObject.SetActive(mp);
        if (mp)
        {
            player2Image.sprite = result == Result.Player2 ? winSprite
                : result == Result.Player1 ? loseSprite
                : winSprite;
            player2Image.preserveAspect = true;
        }
        if (winPanel) winPanel.SetActive(true);
 
        StartCoroutine(BlurScreen());
        
        if (freezeGameOnWin) Time.timeScale = 0f;
    }
    
    
    private IEnumerator BlurScreen()
    {
        var cam = Camera.main;
        if (cam) cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
 
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var dof = profile.Add<DepthOfField>(true);
        dof.mode.Override(DepthOfFieldMode.Gaussian);
        dof.gaussianStart.Override(0f);
        dof.gaussianEnd.Override(0.5f);
        dof.gaussianMaxRadius.Override(1.5f);
        dof.highQualitySampling.Override(true);
 
        var volume = new GameObject("WinBlur").AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 100;
        volume.sharedProfile = profile;
        volume.weight = 0f;
 
        for (float t = 0f; t < blurFadeTime; t += Time.unscaledDeltaTime)
        {
            volume.weight = t / blurFadeTime;
            yield return null;
        }
        volume.weight = 1f;
    }
    
    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
