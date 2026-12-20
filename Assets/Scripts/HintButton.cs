using TMPro;
using UnityEngine;

/// <summary>
/// A hint button's price chip, swapped for a count badge while the player has free hints
/// of this kind from the fortune wheel (those are used before coins).
/// </summary>
public class HintButton : MonoBehaviour
{
    [SerializeField] private GameObject costChip;
    [SerializeField] private GameObject badge;
    [SerializeField] private TMP_Text badgeText;

    public void SetStock(int stock)
    {
        costChip.SetActive(stock <= 0);
        badge.SetActive(stock > 0);
        badgeText.text = stock.ToString();
    }
}
