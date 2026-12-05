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
            if (Keyboard.current.wKey.isPressed) input.x++;
            if (Keyboard.current.sKey.isPressed) input.x--;
            if (Keyboard.current.aKey.isPressed) input.y++;
            if (Keyboard.current.dKey.isPressed) input.y--;
            
        }
        
        honey.Move(input.normalized);
    }
}
