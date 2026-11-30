// NavMeshBaker.cs
//
// Builds the navigation mesh (the walkable area enemies path-find on) when
// the scene starts, so there is no manual "Bake" step to remember after
// changing the level. Runs before every other script.
//
// SETUP: put one in the scene (Momentum > Add Enemies To Scene does it).
// "geometryLayers" = layers whose colliders form the level: the floor
// becomes walkable, walls become obstacles.

using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;

[DefaultExecutionOrder(-1000)]
public class NavMeshBaker : MonoBehaviour
{
    [SerializeField] private LayerMask geometryLayers;

    private void Awake()
    {
        NavMeshSurface surface = GetComponent<NavMeshSurface>();
        if (surface == null)
        {
            surface = gameObject.AddComponent<NavMeshSurface>();
        }

        if (geometryLayers.value == 0)
        {
            geometryLayers = LayerMask.GetMask("Ground", "Wall");
        }

        surface.collectObjects = CollectObjects.All;
        surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
        surface.layerMask = geometryLayers;
        surface.BuildNavMesh();
    }
}
