using UnityEngine;
using UnityEngine.Events;

[RequireComponent(typeof(Collider))]
public class ClickableObject : MonoBehaviour
{
    [Header("Optional Audio")]
    public AudioSource clickSound;

    [Header("Click Actions")]
    public UnityEvent onObjectClicked;

    private void OnMouseDown()
    {
        if (clickSound != null)
        {
            clickSound.PlayOneShot(clickSound.clip);
        }

        onObjectClicked?.Invoke();
    }
}