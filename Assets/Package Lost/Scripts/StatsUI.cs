using TMPro;
using UnityEngine;

public class StatsUI : MonoBehaviour
{
    [SerializeField] private TMP_Text statsText;

    private void Update()
    {
        statsText.text = PlayerStats.Local != null ? PlayerStats.Local.Summary : "";
    }
}