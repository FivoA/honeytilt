using UnityEngine;
using UnityEngine.InputSystem;

public class SimpleInput : MonoBehaviour
{

    [SerializeField] private HoneySimulation honey;
    void Update()
    {
        Vector2 input = Vector2.zero;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.wKey.isPressed) input.y++;
            if (Keyboard.current.sKey.isPressed) input.y--;
            if (Keyboard.current.aKey.isPressed) input.x--;
            if (Keyboard.current.dKey.isPressed) input.x++;
            
        }
        
        honey.Move(input.normalized);
    }
}
