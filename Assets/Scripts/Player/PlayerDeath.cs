using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement; 

[RequireComponent(typeof(Rigidbody))]
public class PlayerDeath : MonoBehaviour
{
    [SerializeField] private PlayerHealth playerHealth;
    [SerializeField] private PlayerAttack playerAttack;

    [SerializeField, Min(0f)] private float fallTorque = 2f;

    private Rigidbody rb;
    private PlayerInput playerInput;
    private bool isDead = false;


    public Canvas DeathUI;
    public Canvas WeaponUI;

    public AudioSource MusicPlayer;
    public AudioClip GameOverSong;

    private void Awake()
    {
        DeathUI.enabled=false;
        WeaponUI.enabled=true;

        rb = GetComponent<Rigidbody>();
        playerInput = GetComponent<PlayerInput>();

        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (playerAttack == null)
            playerAttack = GetComponent<PlayerAttack>();
    }

    private void Update()
    {
        if (!isDead && playerHealth != null &&
            playerHealth.CurrentHealth <= 0f)
        {
            Die();
        }
    }

    private void Die()
    {
        isDead = true;

        // 1. 關閉玩家攻擊
        if (playerAttack != null)
            playerAttack.enabled = false;

        // 2. 關閉玩家輸入
        if (playerInput != null)
            playerInput.enabled = false;

        // 3. 解鎖 X、Z 軸旋轉
        rb.isKinematic = false;
        rb.useGravity = true;

        rb.constraints &=
            ~(RigidbodyConstraints.FreezeRotationX |
              RigidbodyConstraints.FreezeRotationZ);

        // 4. 施加隨機力矩，使玩家傾倒
        Vector2 direction = Random.insideUnitCircle.normalized;

        if (direction.sqrMagnitude < 0.0001f)
            direction = Vector2.right;

        rb.AddTorque(
            new Vector3(direction.x, 0f, direction.y)
            * fallTorque,
            ForceMode.Impulse
        );

        // 5. 呼叫死亡 UI
        deathUI();
    }

    private void deathUI()
    {
        MusicPlayer.Stop();       // 1. 停止目前播放的歌
        MusicPlayer.clip = GameOverSong; // 2. 將音樂替換成新歌
        MusicPlayer.Play();       // 3. 開始播放新歌
        DeathUI.enabled=true;
        WeaponUI.enabled=false;
        // TODO: Death UI and subsequent actions.
    }

    public void ReloadScene()
    {
        // 取得目前作用中的場景名稱，並重新載入它
        string currentSceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(currentSceneName);
    }
}