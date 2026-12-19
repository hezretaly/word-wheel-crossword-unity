using TMPro;
using UnityEngine;

/// <summary>
/// Sets a fixed label (a button caption, a title) from the Strings table when the scene
/// starts, in the player's language. Text that changes at runtime is set from code instead.
/// </summary>
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string key;
    [SerializeField] private string argument; // fills {0}, e.g. a hint's cost; empty for none

    private void Awake()
    {
        GetComponent<TMP_Text>().text = string.IsNullOrEmpty(argument) ? Strings.Get(key) : Strings.Get(key, argument);
    }
}
