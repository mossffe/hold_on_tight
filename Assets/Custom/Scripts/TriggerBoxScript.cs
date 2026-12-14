using UnityEngine;
using UnityEngine.Events;

public class TriggerBoxScript : MonoBehaviour
{
    public string requiredTag = "";

    public UnityEvent onEnter;
    public UnityEvent onExit;

    private void OnTriggerEnter(Collider other)
    {
        onEnter?.Invoke();
    }

    private void OnTriggerExit(Collider other)
    {
        onExit?.Invoke();
    }

    [ContextMenu("Test enter")]
    public void TriggerEnterManual()
    {
        onEnter?.Invoke();
    }

    [ContextMenu("Test exit")]
    public void TriggerExitManual()
    {
        onExit?.Invoke();
    }
}