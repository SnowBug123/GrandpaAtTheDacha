using UnityEngine;
using UnityEngine.EventSystems;

public class ButtonSound : MonoBehaviour,
    IPointerClickHandler,
    IPointerEnterHandler
{
    [SerializeField] private bool playHoverSound = true;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayClick();
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (playHoverSound &&
            AudioManager.Instance != null)
        {
            AudioManager.Instance.PlayHover();
        }
    }
}