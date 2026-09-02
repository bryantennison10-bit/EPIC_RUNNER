using UnityEngine;

namespace Watermelon
{
    [System.Serializable]
    public class EnemyData : AbstractData
    {
        [SerializeField] EnemyType enemyType = EnemyType.Normal;
        public EnemyType EnemyType => enemyType;

        [SerializeField] float movementSpeed = 3f;
        public float MovementSpeed => movementSpeed;

        [SerializeField] bool canShoot = true;
        public bool CanShoot => canShoot;
    }
}
