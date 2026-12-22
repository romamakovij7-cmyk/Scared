using UnityEngine;

public class TriggerCompleteInsideSound : MonoBehaviour
{
    [SerializeField] private AudioSource audioSource;
    private BoxCollider triggerBox;
    private bool hasPlayed = false;

    private void Start()
    {
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        triggerBox = GetComponent<BoxCollider>();
        if (triggerBox == null)
        {
            Debug.LogError("Скрипт вимагає BoxCollider на цьому об'єкті-тригері!");
        }
    }

    private void OnTriggerStay(Collider other)
    {
        // Перевіряємо, чи це гравець
        if (other.gameObject.CompareTag("Player") && triggerBox != null)
        {
            Bounds tBounds = triggerBox.bounds;
            Bounds pBounds = other.bounds;

            // Перевіряємо, чи гравець повністю всередині тригера
            bool isFullyInside =
                pBounds.min.x >= tBounds.min.x && pBounds.max.x <= tBounds.max.x &&
                pBounds.min.y >= tBounds.min.y && pBounds.max.y <= tBounds.max.y &&
                pBounds.min.z >= tBounds.min.z && pBounds.max.z <= tBounds.max.z;

            // Якщо гравець ПОВНІСТЮ всередині
            if (isFullyInside)
            {
                // Запускаємо звук лише один раз при вході в повністю закритий стан
                if (!hasPlayed)
                {
                    if (audioSource != null && !audioSource.isPlaying)
                    {
                        audioSource.Play();
                    }
                    hasPlayed = true;
                }
            }
            // Якщо гравець ХОЧ ТРОХИ висунувся за межі (але ще в тригері)
            else
            {
                if (audioSource != null && audioSource.isPlaying)
                {
                    audioSource.Stop(); // Зупиняємо звук
                }
                hasPlayed = false; // Дозволяємо зіграти знову, якщо знову зайде повністю
            }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.gameObject.CompareTag("Player"))
        {
            // Якщо гравець повністю покинув зону тригера
            if (audioSource != null && audioSource.isPlaying)
            {
                audioSource.Stop(); // Зупиняємо звук
            }
            hasPlayed = false;
        }
    }
}