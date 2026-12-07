using UnityEngine;

namespace QuestBilliards.Fisica
{
    // Referencias del modelo; la superficie y sus colliders se guardan en el prefab.
    public sealed class MesaNivel : MonoBehaviour
    {
        public MeshCollider superficie;
        public PocketTrigger[] troneras;
        public Collider[] bandasYObstaculos;

        public void ConfigurarTroneras()
        {
            foreach (var tronera in troneras) tronera.PlayableBounds = superficie.bounds;
        }
    }
}
