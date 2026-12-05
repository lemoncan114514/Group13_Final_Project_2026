using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(AudioSource))]
public class PlayerWeaponSFXManager : MonoBehaviour
{
    [Header("Weapon Sound Effects")]
    public AudioClip[] meleeSFX;
    public AudioClip[] rangedSFX;
    public AudioClip[] rangedReloadSFX;

    private AudioSource audioSource;

    private void Awake()
    {
        audioSource = GetComponent<AudioSource>();
    }

    // 0 = Gun Attack
    // 1 = Melee Attack
    // 2 = Gun Reload
    public void PlayWeaponSFX(int weapontype, int weaponskin)
    {
        AudioClip[] clips;

        switch (weapontype)
        {
            case 0:
                clips = rangedSFX;
                break;

            case 1:
                clips = meleeSFX;
                break;

            case 2:
                clips = rangedReloadSFX;
                break;

            default:
                return;
        }

        if (clips == null ||
            weaponskin < 0 ||
            weaponskin >= clips.Length)
        {
            return;
        }

        AudioClip clip = clips[weaponskin];

        if (clip == null) return;

        audioSource.PlayOneShot(clip);
    }
}