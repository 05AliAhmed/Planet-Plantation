using UnityEngine;
using UnityEngine.UI;

// Plays a sound when this button is pressed.
// You normally never add this: AudioManager gives every button a normal click when a scene loads.
// Add it yourself ONLY to change the sound of a button, for example set it to Cancel on a close (cross)
// button. A button that already has this component keeps its own sound and doesn't also get the click.
[RequireComponent(typeof(Button))]
public class ButtonSfx : MonoBehaviour
{
    [SerializeField] private Sfx sound = Sfx.ButtonClick;

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(OnClick);
    }

    private void OnDestroy()
    {
        if (button != null) button.onClick.RemoveListener(OnClick);
    }

    private void OnClick()
    {
        AudioManager.Play(sound);
    }

    // Adds a ButtonSfx to a button unless it already has one. Use this for buttons created by code.
    public static void Ensure(Button b, Sfx sound = Sfx.ButtonClick)
    {
        if (b == null || b.GetComponent<ButtonSfx>() != null) return;
        ButtonSfx s = b.gameObject.AddComponent<ButtonSfx>();
        s.sound = sound;
    }
}