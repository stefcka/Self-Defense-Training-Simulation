using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Module 3: MUC & Verbal Playlist
/// Combines verbal de-escalation training with physical positioning.
/// </summary>
public class Module3VerbalPhysical : TutorialModuleBase
{
    [Header("Module 3 Exercises")]
    [SerializeField] private FencePositionExercise fenceExercise;
    [SerializeField] private DistanceManagementExercise distanceExercise;
    [SerializeField] private TuellerDrillExercise tuellerExercise;
    [SerializeField] private GetOffTheLineExercise getOffLineExercise;
    [SerializeField] private VerbalPlaylistExercise verbalPlaylistExercise;
    [SerializeField] private VolumeWithoutAngerExercise volumeExercise;

    [Header("Scoring Weights")]
    [SerializeField] private float fenceWeight = 0.15f;
    [SerializeField] private float distanceWeight = 0.15f;
    [SerializeField] private float tuellerWeight = 0.2f;
    [SerializeField] private float getOffLineWeight = 0.15f;
    [SerializeField] private float verbalWeight = 0.2f;
    [SerializeField] private float volumeWeight = 0.15f;

    protected override void Start()
    {
        moduleName = "MUC & Verbal";
        moduleIndex = 2;

        exercises.Clear();
        if (fenceExercise != null) exercises.Add(fenceExercise);
        if (distanceExercise != null) exercises.Add(distanceExercise);
        if (tuellerExercise != null) exercises.Add(tuellerExercise);
        if (getOffLineExercise != null) exercises.Add(getOffLineExercise);
        if (verbalPlaylistExercise != null) exercises.Add(verbalPlaylistExercise);
        if (volumeExercise != null) exercises.Add(volumeExercise);

        base.Start();
    }

    protected override float CalculateModuleScore()
    {
        if (exerciseScores.Count < 6) return base.CalculateModuleScore();

        return exerciseScores[0] * fenceWeight +
               exerciseScores[1] * distanceWeight +
               exerciseScores[2] * tuellerWeight +
               exerciseScores[3] * getOffLineWeight +
               exerciseScores[4] * verbalWeight +
               exerciseScores[5] * volumeWeight;
    }

    public (float fence, float distance, float tueller, float getOffLine, float verbal, float volume) GetExerciseScores()
    {
        return (
            exerciseScores.Count > 0 ? exerciseScores[0] : 0f,
            exerciseScores.Count > 1 ? exerciseScores[1] : 0f,
            exerciseScores.Count > 2 ? exerciseScores[2] : 0f,
            exerciseScores.Count > 3 ? exerciseScores[3] : 0f,
            exerciseScores.Count > 4 ? exerciseScores[4] : 0f,
            exerciseScores.Count > 5 ? exerciseScores[5] : 0f
        );
    }
}
