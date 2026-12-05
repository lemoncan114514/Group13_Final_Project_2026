using UnityEngine;
using TMPro;

public class PlayerUI : MonoBehaviour
{
    [Header("Player Components")]
    public PlayerHealth playerHealth;
    public PlayerAttack playerAttack;

    [Header("UI Text")]
    public TMP_Text UIHealthText;
    public TMP_Text UIAmmoText;

    private void Awake()
    {
        if (playerHealth == null)
            playerHealth = GetComponent<PlayerHealth>();

        if (playerAttack == null)
            playerAttack = GetComponent<PlayerAttack>();
    }

    private void LateUpdate()
    {
        // 更新血量
        if (playerHealth != null && UIHealthText != null)
        {
            UIHealthText.text = Mathf.CeilToInt(
                Mathf.Max(0f, playerHealth.CurrentHealth)
            ).ToString();
        }

        // 更新彈藥
        if (playerAttack != null && UIAmmoText != null)
        {
            UIAmmoText.text =
                playerAttack.rangedCurrentAmmo + " / " +
                playerAttack.rangedStorageAmmo;
        }
    }
}