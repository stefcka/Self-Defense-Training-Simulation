using UnityEngine;

/// <summary>
/// Module 4: Physical Defense
/// Palm strike training with target zones.
/// Note: Elbow strikes are dev-mode only.
/// </summary>
public class Module4PhysicalDefense : TutorialModuleBase
{
    [Header("Module 4 Exercises")]
    [SerializeField] private PalmStrikeExercise palmStrikeExercise;
    [SerializeField] private TutorialExercise targetSequenceExercise;
    [SerializeField] private TutorialExercise comboExercise;

    [Header("Training Dummy")]
    [SerializeField] private TrainingDummy trainingDummy;

    [Header("Dev Mode")]
    [SerializeField] private bool devModeEnabled = false;
    [SerializeField] private TutorialExercise elbowStrikeExercise;

    protected override void Start()
    {
        moduleName = "Physical Defense";
        moduleIndex = 3;

        exercises.Clear();
        if (palmStrikeExercise != null) exercises.Add(palmStrikeExercise);
        if (targetSequenceExercise != null) exercises.Add(targetSequenceExercise);
        if (comboExercise != null) exercises.Add(comboExercise);

        // Only add elbow strikes in dev mode
        if (devModeEnabled && elbowStrikeExercise != null)
        {
            exercises.Add(elbowStrikeExercise);
        }

        base.Start();
    }

    protected override float CalculateModuleScore()
    {
        // Palm strike heavily weighted
        if (exerciseScores.Count < 3) return base.CalculateModuleScore();

        return exerciseScores[0] * 0.4f + // Palm strike
               exerciseScores[1] * 0.3f + // Target sequence
               exerciseScores[2] * 0.3f;  // Combo
    }

    public void EnableDevMode(bool enable)
    {
        devModeEnabled = enable;
    }
}
