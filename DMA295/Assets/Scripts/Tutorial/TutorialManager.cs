using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages the tutorial hub and module progression.
/// Tracks completion status, enforces prerequisites, and handles navigation.
///
/// Per TDD: Modules 1 (Situational Awareness) and 3 (MUC/Verbal) are
/// required before the main bus stop scenario.
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Header("Module Doors")]
    [SerializeField] private TutorialDoor[] moduleDoors;

    [Header("Prerequisites")]
    [SerializeField] private int[] scenarioPrerequisites = { 1, 3 }; // Module 1 and 3 required

    [Header("Current State")]
    [SerializeField] private int currentModule = -1;
    [SerializeField] private int currentExercise = 0;

    // Progress data
    private TutorialProgress progress;

    // Events
    public event System.Action<int> OnModuleStarted;
    public event System.Action<int, float> OnModuleCompleted;
    public event System.Action<int, int> OnExerciseStarted;
    public event System.Action<int, int, float> OnExerciseCompleted;

    public TutorialProgress Progress => progress;
    public int CurrentModule => currentModule;
    public int CurrentExercise => currentExercise;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        LoadProgress();
    }

    private void Start()
    {
        UpdateDoorStates();
    }

    #region Progress Management

    private void LoadProgress()
    {
        string json = PlayerPrefs.GetString("TutorialProgress", "");
        if (!string.IsNullOrEmpty(json))
        {
            progress = JsonUtility.FromJson<TutorialProgress>(json);
        }
        else
        {
            progress = new TutorialProgress();
        }
    }

    private void SaveProgress()
    {
        string json = JsonUtility.ToJson(progress);
        PlayerPrefs.SetString("TutorialProgress", json);
        PlayerPrefs.Save();
    }

    public bool IsModuleUnlocked(int moduleIndex)
    {
        // Module 1 is always unlocked
        if (moduleIndex == 0) return true;

        // Other modules unlock after completing the previous one
        return progress.IsModuleCompleted(moduleIndex - 1);
    }

    public bool IsModuleCompleted(int moduleIndex)
    {
        return progress.IsModuleCompleted(moduleIndex);
    }

    public float GetModuleScore(int moduleIndex)
    {
        return progress.GetModuleScore(moduleIndex);
    }

    public bool CanAccessScenario()
    {
        foreach (int prereq in scenarioPrerequisites)
        {
            if (!progress.IsModuleCompleted(prereq - 1)) // Convert to 0-indexed
                return false;
        }
        return true;
    }

    #endregion

    #region Module Navigation

    public void StartModule(int moduleIndex)
    {
        if (!IsModuleUnlocked(moduleIndex))
        {
            Debug.LogWarning($"[TutorialManager] Module {moduleIndex + 1} is locked");
            return;
        }

        currentModule = moduleIndex;
        currentExercise = 0;

        OnModuleStarted?.Invoke(moduleIndex);

        // Load module scene
        string sceneName = GetModuleSceneName(moduleIndex);
        if (!string.IsNullOrEmpty(sceneName))
        {
            GameManager.Instance?.LoadScene(sceneName);
        }
    }

    public void CompleteModule(int moduleIndex, float score)
    {
        progress.SetModuleCompleted(moduleIndex, score);
        SaveProgress();

        OnModuleCompleted?.Invoke(moduleIndex, score);

        UpdateDoorStates();

        // Return to hub
        ReturnToHub();
    }

    public void StartExercise(int exerciseIndex)
    {
        currentExercise = exerciseIndex;
        OnExerciseStarted?.Invoke(currentModule, exerciseIndex);
    }

    public void CompleteExercise(int exerciseIndex, float score)
    {
        progress.SetExerciseScore(currentModule, exerciseIndex, score);
        SaveProgress();

        OnExerciseCompleted?.Invoke(currentModule, exerciseIndex, score);
    }

    public void NextExercise()
    {
        currentExercise++;
        OnExerciseStarted?.Invoke(currentModule, currentExercise);
    }

    public void PreviousExercise()
    {
        if (currentExercise > 0)
        {
            currentExercise--;
            OnExerciseStarted?.Invoke(currentModule, currentExercise);
        }
    }

    public void ReturnToHub()
    {
        currentModule = -1;
        currentExercise = 0;
        GameManager.Instance?.LoadScene("TutorialHub");
    }

    #endregion

    #region Door Management

    private void UpdateDoorStates()
    {
        if (moduleDoors == null) return;

        for (int i = 0; i < moduleDoors.Length; i++)
        {
            if (moduleDoors[i] != null)
            {
                moduleDoors[i].SetState(
                    IsModuleUnlocked(i),
                    IsModuleCompleted(i),
                    GetModuleScore(i)
                );
            }
        }
    }

    public void RegisterDoor(TutorialDoor door, int moduleIndex)
    {
        if (moduleDoors == null || moduleIndex >= moduleDoors.Length)
        {
            var newDoors = new TutorialDoor[moduleIndex + 1];
            if (moduleDoors != null)
                moduleDoors.CopyTo(newDoors, 0);
            moduleDoors = newDoors;
        }

        moduleDoors[moduleIndex] = door;
        UpdateDoorStates();
    }

    #endregion

    #region Helpers

    private string GetModuleSceneName(int moduleIndex)
    {
        return moduleIndex switch
        {
            0 => "Tutorial_Module1_Awareness",
            1 => "Tutorial_Module2_Psychology",
            2 => "Tutorial_Module3_Verbal",
            3 => "Tutorial_Module4_Physical",
            4 => "Tutorial_Module5_Mental",
            _ => ""
        };
    }

    public string GetModuleName(int moduleIndex)
    {
        return moduleIndex switch
        {
            0 => "Situational Awareness",
            1 => "Criminal Psychology",
            2 => "MUC & Verbal Playlist",
            3 => "Physical Defense",
            4 => "Mental Preparedness",
            _ => "Unknown"
        };
    }

    public Color GetModuleColor(int moduleIndex)
    {
        return moduleIndex switch
        {
            0 => new Color(1f, 0.9f, 0.2f),      // Yellow
            1 => new Color(0.2f, 0.5f, 1f),      // Blue
            2 => new Color(0.2f, 0.8f, 0.3f),    // Green
            3 => new Color(1f, 0.3f, 0.2f),      // Red
            4 => new Color(0.7f, 0.3f, 1f),      // Purple
            _ => Color.white
        };
    }

    [ContextMenu("Reset Progress")]
    public void ResetProgress()
    {
        progress = new TutorialProgress();
        SaveProgress();
        UpdateDoorStates();
        Debug.Log("[TutorialManager] Progress reset");
    }

    #endregion
}

/// <summary>
/// Serializable progress data for tutorials.
/// </summary>
[System.Serializable]
public class TutorialProgress
{
    public bool[] modulesCompleted = new bool[5];
    public float[] moduleScores = new float[5];
    public float[][] exerciseScores = new float[5][];

    public TutorialProgress()
    {
        for (int i = 0; i < 5; i++)
        {
            exerciseScores[i] = new float[10]; // Max 10 exercises per module
        }
    }

    public bool IsModuleCompleted(int index)
    {
        if (index < 0 || index >= modulesCompleted.Length) return false;
        return modulesCompleted[index];
    }

    public void SetModuleCompleted(int index, float score)
    {
        if (index < 0 || index >= modulesCompleted.Length) return;
        modulesCompleted[index] = true;
        moduleScores[index] = score;
    }

    public float GetModuleScore(int index)
    {
        if (index < 0 || index >= moduleScores.Length) return 0;
        return moduleScores[index];
    }

    public void SetExerciseScore(int moduleIndex, int exerciseIndex, float score)
    {
        if (moduleIndex < 0 || moduleIndex >= exerciseScores.Length) return;
        if (exerciseIndex < 0 || exerciseIndex >= exerciseScores[moduleIndex].Length) return;
        exerciseScores[moduleIndex][exerciseIndex] = score;
    }

    public float GetExerciseScore(int moduleIndex, int exerciseIndex)
    {
        if (moduleIndex < 0 || moduleIndex >= exerciseScores.Length) return 0;
        if (exerciseIndex < 0 || exerciseIndex >= exerciseScores[moduleIndex].Length) return 0;
        return exerciseScores[moduleIndex][exerciseIndex];
    }
}
