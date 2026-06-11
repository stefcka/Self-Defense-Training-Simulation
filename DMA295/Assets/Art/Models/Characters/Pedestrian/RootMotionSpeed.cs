using UnityEngine;

public class RootMotionSpeed : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] private float speedMultiplier = 1f;

    private void Start()
    {
        if (animator == null)
            animator = GetComponent<Animator>();
    }

    private void OnAnimatorMove()
    {
        if (animator == null) return;

        transform.position += animator.deltaPosition * speedMultiplier;
        transform.rotation *= animator.deltaRotation;
    }
}
