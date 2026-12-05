using UnityEngine;

// Level exit. Needs a trigger collider. The player (tag "Players") walking in loads nextScene with a fade.
// Tick "Finish Run" on the last level's exit to stop the run timer and show the victory screen in MainMenu.
[RequireComponent(typeof(Collider))]
public class LevelExit : MonoBehaviour
{
    public string nextScene = "Level2";
    public bool finishRun;

    bool used;

    void Reset() => GetComponent<Collider>().isTrigger = true;

    void OnTriggerEnter(Collider other)
    {

        if (used || !other.CompareTag("Players")) return;
        used = true;
        if (finishRun) MainMenu.FinishRun();

        SceneFader.Load(nextScene);
    }
}
