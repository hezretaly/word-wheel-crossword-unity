using UnityEngine;
using UnityEngine.UI;

/// <summary>Plays the tap sound when this button is clicked.</summary>
[RequireComponent(typeof(Button))]
public class ClickSound : MonoBehaviour
{
    private void Awake() => GetComponent<Button>().onClick.AddListener(() => AudioManager.Play(Sound.Tap));
}
