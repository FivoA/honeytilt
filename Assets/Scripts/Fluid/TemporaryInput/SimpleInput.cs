using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

public class SimpleInput : MonoBehaviour
{
    public enum KeyScheme { WASD, Arrows }
    [SerializeField] private HoneySimulation honey;
    [SerializeField] private KeyScheme keys = KeyScheme.WASD;
    
    [Tooltip("In singleplayer, accept both WASD and arrow keys")]
    [SerializeField] private bool bothInSingleplayer = true;
    
    void Update()
    {
        var kb = Keyboard.current;
        if (kb == null) return;

        bool both = bothInSingleplayer && !GameSettings.IsMultiplayer;
        Vector2 input = Vector2.zero;
        
        if (keys == KeyScheme.WASD || both)
            input += Read(kb.wKey, kb.sKey, kb.aKey, kb.dKey);
 
        if (keys == KeyScheme.Arrows || both)
            input += Read(kb.upArrowKey, kb.downArrowKey, kb.leftArrowKey, kb.rightArrowKey);
        
        honey.Move(input.normalized);
    }
    
    private static Vector2 Read(KeyControl up, KeyControl down, KeyControl left, KeyControl right)
    {
        Vector2 v = Vector2.zero;
        if (up.isPressed)    v.y++;
        if (down.isPressed)  v.y--;
        if (left.isPressed)  v.x--;
        if (right.isPressed) v.x++;
        return v;
    }
}
