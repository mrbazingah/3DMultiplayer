using System;
using UnityEngine;
using UnityEngine.EventSystems;

public class HoldButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler, IDragHandler
{
    [SerializeField] float holdDelay = 1f;
    [SerializeField] float repeatInterval = 0.05f;

    public event Action OnStep;

    bool isHeld;
    float nextStepTime;

    void Update()
    {
        if (!isHeld || Time.unscaledTime < nextStepTime) { return; }

        nextStepTime = Time.unscaledTime + repeatInterval;
        OnStep?.Invoke();
    }

    void OnDisable()
    {
        isHeld = false;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left) { return; }

        isHeld = true;
        nextStepTime = Time.unscaledTime + holdDelay;
        OnStep?.Invoke();
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        isHeld = false;
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        isHeld = false;
    }

    // Stops the scroll panel from taking over the press when the mouse moves a little
    public void OnDrag(PointerEventData eventData) { }
}
