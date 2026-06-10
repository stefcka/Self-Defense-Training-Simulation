using UnityEngine;

public class RootMotionSpeed : MonoBehaviour
{
    public Animator animator;
    public float speedMultiplier = 1f;

    void OnAnimatorMove()
    {
        transform.position += animator.deltaPosition * speedMultiplier;
        transform.rotation *= animator.deltaRotation;
    }
}