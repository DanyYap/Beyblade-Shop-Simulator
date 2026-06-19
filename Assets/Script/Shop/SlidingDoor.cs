using UnityEngine;

public class SlidingDoor : MonoBehaviour
{
    private Animator animator;
    private int peopleCount = 0; // Track multiple people/NPCs inside
    private AudioSource audioSource;

    void Start()
    {
        animator = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player") || other.CompareTag("NPC"))
        {
            peopleCount++;
            animator.SetBool("isPeople", true);
            audioSource.PlayOneShot(audioSource.clip);
        }
    }

    void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player") || other.CompareTag("NPC"))
        {
            peopleCount--;

            // Only close when everyone has left
            if (peopleCount <= 0)
            {
                peopleCount = 0; // safety clamp
                animator.SetBool("isPeople", false);
            }
        }
    }
}

