using UnityEngine;

/// <summary>
/// Module 5: Mental Preparedness
/// Stress inoculation and mental rehearsal training.
/// </summary>
public class Module5MentalPreparedness : TutorialModuleBase
{
    [Header("Module 5 Exercises")]
    [SerializeField] private TutorialExercise guidedVisualizationExercise;
    [SerializeField] private StressInoculationDrillExercise stressInoculationExercise;

    [Header("Stress Effects")]
    [SerializeField] private TunnelVisionController tunnelVision;
    [SerializeField] private StressResponseSimulator stressResponse;

    [Header("Scoring")]
    [SerializeField] private float visualizationWeight = 0.3f;
    [SerializeField] private float stressInoculationWeight = 0.7f;

    protected override void Start()
    {
        moduleName = "Mental Preparedness";
        moduleIndex = 4;

        exercises.Clear();
        if (guidedVisualizationExercise != null) exercises.Add(guidedVisualizationExercise);
        if (stressInoculationExercise != null) exercises.Add(stressInoculationExercise);

        // Find stress controllers
        if (tunnelVision == null)
            tunnelVision = TunnelVisionController.Instance;
        if (stressResponse == null)
            stressResponse = StressResponseSimulator.Instance;

        base.Start();
    }

    public override void CompleteModule()
    {
        // Ensure all stress effects are cleared
        if (tunnelVision != null)
            tunnelVision.Clear();
        if (stressResponse != null)
            stressResponse.ClearStress();

        base.CompleteModule();
    }

    protected override float CalculateModuleScore()
    {
        if (exerciseScores.Count < 2) return base.CalculateModuleScore();

        return exerciseScores[0] * visualizationWeight +
               exerciseScores[1] * stressInoculationWeight;
    }

    /// <summary>
    /// Gets the stress inoculation result.
    /// </summary>
    public StressInoculationDrillExercise.DrillResult GetStressInoculationResult()
    {
        return stressInoculationExercise?.GetResult();
    }
}
