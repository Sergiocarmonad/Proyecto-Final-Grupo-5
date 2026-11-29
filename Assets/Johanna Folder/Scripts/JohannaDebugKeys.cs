using Game.Reef;
using UnityEngine;
using UnityEngine.InputSystem;

// teclas de prueba
public class JohannaDebugKeys : MonoBehaviour
{
    private void Update()
    {
        // F1 tinta
        if (Keyboard.current.f1Key.wasPressedThisFrame)
        {
            FindFirstObjectByType<ScreenInkController>().AddInk(0.35f);
        }

        // F2 limpiar
        if (Keyboard.current.f2Key.wasPressedThisFrame)
        {
            FindFirstObjectByType<ScreenInkController>().CleanInk(1f);
        }

        // F3 pez
        if (Keyboard.current.f3Key.wasPressedThisFrame)
        {
            Transform cam = Camera.main.transform;
            FindFirstObjectByType<JohannaFishBonus>().AddBonus(cam.position + cam.forward * 6f);
        }

        // F4 perder
        if (Keyboard.current.f4Key.wasPressedThisFrame)
        {
            ReefHealth reef = FindFirstObjectByType<ReefHealth>();
            reef.ApplyDamage(reef.CurrentHealth + 1f);
        }
    }
}
