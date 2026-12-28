using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private Transform player;
    [SerializeField] private float fallLimit = -8f;

    [Header("Interface")]
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private GameObject endPanel;
    [SerializeField] private TMP_Text endTitle;

    [Header("Audio")]
    [SerializeField] private AudioClip loseClip;
    [SerializeField] private AudioClip winClip;

    private int score;
    private bool gameOver;
    private bool died;
    private bool checkpointActive;
    // Only the next death retry may carry a checkpoint into a new scene instance.
    private static string retryScene;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRetry() => retryScene = null;

    public bool ActivateCheckpoint(Transform walker)
    {
        if (gameOver || checkpointActive || walker != player) return false;
        checkpointActive = true;
        return true;
    }

    public bool RestoreCheckpoint(Transform spawn)
    {
        if (!checkpointActive || !spawn) return false;
        Vector3 p = spawn.position;
        p.z = player.position.z;
        player.position = p;
        if (player.TryGetComponent(out Rigidbody2D body))
        {
            body.position = p;
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
        }
        var cameraFollow = FindAnyObjectByType<CameraFollow>();
        if (cameraFollow) cameraFollow.SnapToPlayer();
        return true;
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        checkpointActive = retryScene != null && retryScene == gameObject.scene.path;
        retryScene = null;
        Time.timeScale = 1f;   // a restart arrives here from a frozen game
    }

    void Start()
    {
        ShowScore();
    }

    void Update()
    {
        if (!gameOver && player.position.y < fallLimit)
        {
            PlayerDied();
        }
    }

    public void AddScore(int points)
    {
        score += points;
        ShowScore();
    }

    public void PlayerDied()
    {
        if (gameOver) return;
        died = true;
        EndGame("Game over", loseClip);
    }

    public void LevelComplete()
    {
        EndGame("Level complete!", winClip);
    }

    public void Restart()
    {
        var scene = SceneManager.GetActiveScene();
        retryScene = died && checkpointActive ? scene.path : null;
        SceneManager.LoadScene(scene.name);
    }

    private void EndGame(string title, AudioClip clip)
    {
        if (gameOver) return;
        gameOver = true;
        endTitle.text = title;
        endPanel.SetActive(true);
        AudioManager.Instance.PlaySfx(clip);
        Time.timeScale = 0f;
    }

    private void ShowScore()
    {
        scoreText.text = $"Score: {score}";
    }
}


