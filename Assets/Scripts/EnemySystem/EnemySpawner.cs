using System.Collections;
using UnityEngine;

namespace EmotionsGame.Enemies
{
    [DisallowMultipleComponent]
    public sealed class EnemySpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private EnemyConfigSO[] enemyTypes;
        [SerializeField] private Transform assignedTarget;
        [SerializeField] private string targetTag = "Player";
        [SerializeField] private Transform[] spawnPoints;

        [Header("Activation")]
        [SerializeField, Min(0f)] private float initialDelay = 2f;
        [SerializeField, Min(0f)] private float activationDistance = 15f;

        [Header("Limits")]
        [SerializeField, Min(0)] private int maxEnemiesPerLevel = 6;

        [Header("Waves")]
        [SerializeField, Min(1)] private int enemiesPerWave = 1;
        [SerializeField, Min(0)] private int waveIncrement = 0;
        [SerializeField, Min(0f)] private float wavePause = 8f;
        [SerializeField, Min(0)] private int maxActiveEnemies = 2;

        [Header("Spawn Timing & Spread")]
        [SerializeField, Min(0f)] private float spawnInterval = 1.2f;
        [SerializeField, Min(0.05f)] private float minimumSpawnInterval = 0.5f;
        [SerializeField, Min(0f)] private float intervalReductionPerWave = 0f;
        [SerializeField, Min(0f)] private float spawnRadius = 5f;

        [Header("Spawn Above Target")]
        [SerializeField] private bool spawnAboveTarget = true;
        [SerializeField, Min(0f)] private float minSpawnHeight = 3f;
        [SerializeField, Min(0f)] private float maxSpawnHeight = 5f;
        [SerializeField, Min(0f)] private float horizontalSpread = 1f;

        private Transform target;
        private Coroutine spawnRoutine;
        private int waveIndex;
        private int spawnedTotal;

        public int SpawnedCount => spawnedTotal;
        public int MaxEnemies => maxEnemiesPerLevel;

        private void Start()
        {
            ResetSpawner();
        }

        public void ResetSpawner()
        {
            StopSpawnRoutine();
            target = null;
            waveIndex = 0;
            spawnedTotal = 0;
            EnemyPool.Instance?.ResetPool();
            spawnRoutine = StartCoroutine(SpawnLoop());
        }

        private IEnumerator SpawnLoop()
        {
            yield return new WaitForSeconds(initialDelay);

            while (spawnedTotal < maxEnemiesPerLevel)
            {
                if (target == null)
                {
                    target = TargetResolver.Resolve(null, targetTag, ref target);
                }

                if (target != null && Vector3.Distance(transform.position, target.position) <= activationDistance)
                {
                    yield return SpawnWave();
                    yield return new WaitForSeconds(wavePause);
                }
                else
                {
                    yield return null;
                }
            }
        }

        private IEnumerator SpawnWave()
        {
            int remaining = maxEnemiesPerLevel - spawnedTotal;
            int count = Mathf.Min(enemiesPerWave + waveIncrement * waveIndex, remaining);
            if (count <= 0)
            {
                yield break;
            }

            float interval = Mathf.Max(minimumSpawnInterval, spawnInterval - intervalReductionPerWave * waveIndex);
            waveIndex++;

            for (int i = 0; i < count; i++)
            {
                if (SpawnOne())
                {
                    spawnedTotal++;
                }

                yield return new WaitForSeconds(interval);
            }
        }

        private bool SpawnOne()
        {
            if (enemyTypes == null || enemyTypes.Length == 0)
            {
                return false;
            }

            EnemyPool pool = EnemyPool.Instance;
            if (pool == null || (maxActiveEnemies > 0 && pool.ActiveCount >= maxActiveEnemies))
            {
                return false;
            }

            EnemyConfigSO config = enemyTypes[Random.Range(0, enemyTypes.Length)];
            EnemyController enemy = pool.Get(GetSpawnPosition(), Quaternion.identity);

            if (enemy == null)
            {
                return false;
            }

            enemy.Initialize(config, target);
            return true;
        }

        private Vector3 GetSpawnPosition()
        {
            if (spawnAboveTarget)
            {
                Vector3 origin = target != null ? target.position : transform.position;
                Vector2 offset = Random.insideUnitCircle * horizontalSpread;
                return origin + new Vector3(offset.x, Random.Range(minSpawnHeight, maxSpawnHeight), offset.y);
            }

            if (spawnPoints != null && spawnPoints.Length > 0)
            {
                Transform point = spawnPoints[Random.Range(0, spawnPoints.Length)];
                return point != null ? point.position : transform.position;
            }

            Vector2 groundOffset = Random.insideUnitCircle * spawnRadius;
            return transform.position + new Vector3(groundOffset.x, 0f, groundOffset.y);
        }

        private void OnValidate()
        {
            maxSpawnHeight = Mathf.Max(minSpawnHeight, maxSpawnHeight);
            horizontalSpread = Mathf.Max(0f, horizontalSpread);
        }

        private void OnDisable()
        {
            StopSpawnRoutine();
        }

        private void OnDestroy()
        {
            StopSpawnRoutine();
        }

        private void StopSpawnRoutine()
        {
            if (spawnRoutine == null)
            {
                return;
            }

            StopCoroutine(spawnRoutine);
            spawnRoutine = null;
        }
    }
}
