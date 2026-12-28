using System.Collections;
using TMPro;
using UnityEngine;

// Run after the camera and parallax layers have recorded their initial positions.
[DefaultExecutionOrder(200)]
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class Checkpoint : MonoBehaviour
{
    [SerializeField] private Transform respawnPoint;
    [SerializeField] private Sprite off, quarter, half, threeQuarters, full;
    [SerializeField, Min(0.01f)] private float frameSeconds = 0.1f;

    [Header("Optional effects")]
    [SerializeField] private ParticleSystem confetti;
    [SerializeField] private TMP_Text message;
    [SerializeField] private AudioClip activationSound;

    private SpriteRenderer lamp;
    private BoxCollider2D zone;

    void Start()
    {
        lamp = GetComponent<SpriteRenderer>();
        zone = GetComponent<BoxCollider2D>();
        zone.isTrigger = true;
        if (message) message.gameObject.SetActive(false);
        if (confetti) confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        if (!respawnPoint || !off || !quarter || !half || !threeQuarters || !full || !GameManager.Instance)
        {
            Debug.LogError("Checkpoint needs Respawn Point, five sprites and a GameManager.", this);
            zone.enabled = false;
            return;
        }
        bool restored = GameManager.Instance.RestoreCheckpoint(respawnPoint);
        lamp.sprite = restored ? full : off;
        zone.enabled = !restored;
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        Transform walker = other.attachedRigidbody ? other.attachedRigidbody.transform : other.transform;
        if (!zone.enabled || !GameManager.Instance.ActivateCheckpoint(walker)) return;
        zone.enabled = false;
        StartCoroutine(Charge());
    }

    IEnumerator Charge()
    {
        var wait = new WaitForSeconds(frameSeconds);
        lamp.sprite = quarter;
        yield return wait;
        lamp.sprite = half;
        yield return wait;
        lamp.sprite = threeQuarters;
        yield return wait;
        lamp.sprite = full;
        if (confetti) confetti.Play();
        if (activationSound && AudioManager.Instance) AudioManager.Instance.PlaySfx(activationSound);
        if (!message) yield break;

        message.text = "CHECKPOINT!";
        message.gameObject.SetActive(true);
        Transform label = message.transform;
        Vector3 start = label.localPosition;
        Vector3 scale = label.localScale;
        for (float t = 0; t < 1.4f; t += Time.deltaTime)
        {
            label.localPosition = start + Vector3.up * t;
            label.localScale = scale * Mathf.Lerp(0.6f, 1f, t / 0.14f);
            message.alpha = 1f - Mathf.InverseLerp(0.9f, 1.4f, t);
            yield return null;
        }
        message.gameObject.SetActive(false);
    }
}
