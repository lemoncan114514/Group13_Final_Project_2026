using UnityEngine;
using UnityEngine.UI;

// Start screen + rules panel + victory screen. Buttons' OnClick call these methods.
// The run timer starts on StartGame() and stops when a LevelExit with "Finish Run" is reached.
public class MainMenu : MonoBehaviour
{
    public string firstLevel = "Level1";
    public GameObject menuPanel;
    public GameObject rulesPanel;

    public AudioSource MusicPlayer;
    public AudioClip VictoryMusic;

    [Header("Victory / best time")]
    public GameObject victoryPanel;
    public Text victoryTimeText;
    public Text victoryBestText;
    public GameObject newRecordTag;
    public GameObject bestBadge;
    public Text bestBadgeText;

    const string BestKey = "BugOut_BestTime";
    static float runStart = -1f;
    static float finishedRunTime = -1f;

    // Called by the final LevelExit.
    public static void FinishRun()
    {
        if (runStart >= 0f) finishedRunTime = Time.unscaledTime - runStart;
        runStart = -1f;
    }

    public static string FormatTime(float seconds) =>
        string.Format("{0:00}:{1:00.0}", Mathf.Floor(seconds / 60f), seconds % 60f);

    void Start()
    {
        Time.timeScale = 1f;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
        ShowRules(false);

        if (finishedRunTime >= 0f) ShowVictory(finishedRunTime);
        else if (victoryPanel) victoryPanel.SetActive(false);
        finishedRunTime = -1f;
        RefreshBest();
    }

    void Update()
    {
#if ENABLE_LEGACY_INPUT_MANAGER
        if (rulesPanel && rulesPanel.activeSelf && Input.GetKeyDown(KeyCode.Escape)) CloseRules();
#endif
    }

    public void StartGame()
    {
        runStart = Time.unscaledTime;
        SceneFader.Load(firstLevel);
    }

    public void OpenRules() => ShowRules(true);

    public void CloseRules() => ShowRules(false);

    public void BackToMenu()
    {
        if (victoryPanel) victoryPanel.SetActive(false);
        ShowRules(false);
        RefreshBest();
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void ShowRules(bool show)
    {
        if (menuPanel) menuPanel.SetActive(!show);
        if (rulesPanel) rulesPanel.SetActive(show);
    }

    void ShowVictory(float time)
    {
        MusicPlayer.Stop();
        MusicPlayer.clip = VictoryMusic;
        MusicPlayer.Play();

        float best = PlayerPrefs.GetFloat(BestKey, 0f);
        bool record = best <= 0f || time < best;
        if (record)
        {
            best = time;
            PlayerPrefs.SetFloat(BestKey, best);
            PlayerPrefs.Save();
        }
        if (menuPanel) menuPanel.SetActive(false);
        if (victoryPanel) victoryPanel.SetActive(true);
        if (victoryTimeText) victoryTimeText.text = FormatTime(time);
        if (victoryBestText) victoryBestText.text = "最佳紀錄  " + FormatTime(best);
        if (newRecordTag) newRecordTag.SetActive(record);
    }

    void RefreshBest()
    {
        float best = PlayerPrefs.GetFloat(BestKey, 0f);
        if (bestBadge) bestBadge.SetActive(best > 0f);
        if (bestBadgeText) bestBadgeText.text = FormatTime(best);
    }
}
