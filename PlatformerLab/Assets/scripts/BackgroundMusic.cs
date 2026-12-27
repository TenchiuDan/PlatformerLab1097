using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class BackgroundMusic : MonoBehaviour
{

    private AudioSource music;

    void Awake()
    {
        music = GetComponent<AudioSource>();

        music.loop = true;
        music.playOnAwake = false;
    }

    void Start()
    {
        music.Play();
    }

    void Update()
    {
        if (Time.timeScale == 0f && music.isPlaying)
        {
            music.Stop();
        }
    }
}
