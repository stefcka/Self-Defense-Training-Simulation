using UnityEngine;

/// <summary>
/// Creates an invisible floor collider to prevent falling through ground.
/// Add to any GameObject in the scene.
/// </summary>
public class InvisibleFloor : MonoBehaviour
{
    [SerializeField] private float floorY = 0f;
    [SerializeField] private float floorSize = 100f;
    [SerializeField] private float floorThickness = 0.1f;

    private GameObject floorObject;

    private void Start()
    {
        CreateFloor();
    }

    private void CreateFloor()
    {
        floorObject = new GameObject("InvisibleFloorCollider");
        floorObject.layer = LayerMask.NameToLayer("Default");

        var collider = floorObject.AddComponent<BoxCollider>();
        collider.size = new Vector3(floorSize, floorThickness, floorSize);
        collider.center = Vector3.zero;

        floorObject.transform.position = new Vector3(0, floorY - floorThickness / 2f, 0);

        Debug.Log($"[InvisibleFloor] Created floor collider at Y={floorY}, size={floorSize}x{floorSize}");
    }

    private void OnDestroy()
    {
        if (floorObject != null)
        {
            Destroy(floorObject);
        }
    }
}
