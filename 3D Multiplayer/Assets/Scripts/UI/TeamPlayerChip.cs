using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class TeamPlayerChip : MonoBehaviour
{
    [SerializeField] Image background;
    [SerializeField] Image colorSwatch;
    [SerializeField] TextMeshProUGUI nameText;
    [SerializeField] Color localBackgroundColor;
    [SerializeField] Color localTextColor;

    public void Refresh(PlayerData player)
    {
        colorSwatch.color = player.GetPlayerColor().Value;

        string username = player.GetUsername().Value.ToString();
        if (!player.IsOwner)
        {
            nameText.text = username;
            return;
        }

        // Several players can have the same name
        nameText.text = username + " (you)";
        nameText.color = localTextColor;
        background.color = localBackgroundColor;
    }
}
