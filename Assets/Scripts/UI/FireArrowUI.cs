using TMPro;
using UnityEngine;

/// HUD for the bow: shows how many fire arrows you have, and a "Press E" prompt at a lit fire.
public class FireArrowUI : MonoBehaviour
{
    public PlayerBow bow;
    [Tooltip("Shown while you have fire arrows. Put an icon and the count text inside it.")]
    public GameObject fireArrowGroup;
    public TMP_Text countText;
    [Tooltip("\"Press E to light your arrows\" text, shown when you can dip.")]
    public GameObject dipPrompt;

    void Start()
    {
        if (!bow)
        {
            var p = GameObject.FindWithTag("Player");
            if (p) bow = p.GetComponent<PlayerBow>();
        }
    }

    void Update()
    {
        if (!bow) return;
        bool hasFire = bow.FireArrows > 0;
        if (fireArrowGroup && fireArrowGroup.activeSelf != hasFire) fireArrowGroup.SetActive(hasFire);
        if (countText && hasFire) countText.text = "x" + bow.FireArrows;
        if (dipPrompt && dipPrompt.activeSelf != bow.CanDipNow) dipPrompt.SetActive(bow.CanDipNow);
    }
}
