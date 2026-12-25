using UnityEngine;

public class GoalBehaviour : MonoBehaviour
{
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    [SerializeField] private AudioClip poleClip;

    private bool played = false;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player") && !played)
        {
            AudioManager.Instance.PlaySfx(poleClip);
            played = true;
        }
    }
}
