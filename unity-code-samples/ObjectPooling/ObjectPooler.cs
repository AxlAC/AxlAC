using System.Collections.Generic;
using UnityEngine;

namespace Core.ObjectPooling
{
    /// <summary>
    /// Manages a tag-indexed Object Pooling system that pre-instantiates prefabs
    /// to minimize runtime instantiation and Garbage Collection spikes.
    /// </summary>
    public class ObjectPooler : MonoBehaviour
    {
        /// <summary>
        /// Inspector configuration for an individual object pool.
        /// </summary>
        [System.Serializable]
        public class Pool
        {
            [Tooltip("Unique identifier used to spawn and return objects from this pool.")]
            public string tag;

            [Tooltip("Prefab instantiated to populate this pool.")]
            public GameObject prefab;

            [Tooltip("Initial number of instances pre-instantiated on Awake.")]
            [Min(1)]
            public int initialSize = 10;

            [Tooltip("If enabled, the pool instantiates a new object when empty instead of returning null.")]
            public bool allowExpansion = true;
        }

        public static ObjectPooler Instance { get; private set; }

        [Header("Pool Configuration")]
        [SerializeField] private List<Pool> pools = new List<Pool>();

        private readonly Dictionary<string, Queue<GameObject>> _poolDictionary = new Dictionary<string, Queue<GameObject>>();
        private readonly Dictionary<string, Pool> _poolConfigDictionary = new Dictionary<string, Pool>();

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            InitializePools();
        }

        /// <summary>
        /// Pre-instantiates all configured pools and enqueues their inactive instances.
        /// </summary>
        private void InitializePools()
        {
            foreach (Pool pool in pools)
            {
                if (string.IsNullOrWhiteSpace(pool.tag) || pool.prefab == null)
                {
                    Debug.LogWarning("[ObjectPooler] Skipped a pool entry with an empty tag or missing prefab.");
                    continue;
                }

                if (_poolDictionary.ContainsKey(pool.tag))
                {
                    Debug.LogWarning($"[ObjectPooler] Duplicate pool tag '{pool.tag}' detected. Skipping entry.");
                    continue;
                }

                Queue<GameObject> objectQueue = new Queue<GameObject>(pool.initialSize);

                for (int i = 0; i < pool.initialSize; i++)
                {
                    GameObject obj = CreatePooledInstance(pool.prefab);
                    objectQueue.Enqueue(obj);
                }

                _poolDictionary.Add(pool.tag, objectQueue);
                _poolConfigDictionary.Add(pool.tag, pool);
            }
        }

        /// <summary>
        /// Spawns an object from the specified pool at the given world position and rotation.
        /// </summary>
        /// <param name="poolTag">Tag identifying the target pool.</param>
        /// <param name="position">World position (or local position if parented) to place the object.</param>
        /// <param name="rotation">Initial rotation of the spawned object.</param>
        /// <param name="parent">Optional parent Transform. If null, the object remains unparented in world space.</param>
        /// <returns>The activated GameObject, or null if the pool does not exist or cannot expand.</returns>
        public GameObject SpawnFromPool(string poolTag, Vector3 position, Quaternion rotation, Transform parent = null)
        {
            if (!_poolDictionary.TryGetValue(poolTag, out Queue<GameObject> objectQueue))
            {
                Debug.LogError($"[ObjectPooler] Pool with tag '{poolTag}' does not exist.");
                return null;
            }

            GameObject objToSpawn;

            if (objectQueue.Count > 0)
            {
                objToSpawn = objectQueue.Dequeue();
            }
            else if (_poolConfigDictionary[poolTag].allowExpansion)
            {
                objToSpawn = CreatePooledInstance(_poolConfigDictionary[poolTag].prefab);
            }
            else
            {
                Debug.LogWarning($"[ObjectPooler] Pool '{poolTag}' is empty and expansion is disabled.");
                return null;
            }

            if (parent != null)
            {
                objToSpawn.transform.SetParent(parent, false);
                objToSpawn.transform.localPosition = position;
                objToSpawn.transform.localRotation = rotation;
            }
            else
            {
                objToSpawn.transform.SetParent(null);
                objToSpawn.transform.SetPositionAndRotation(position, rotation);
            }

            objToSpawn.SetActive(true);

            if (objToSpawn.TryGetComponent(out IPoolTaggable taggable))
            {
                taggable.SetPoolTag(poolTag);
            }

            if (objToSpawn.TryGetComponent(out IPooledObject pooledObj))
            {
                pooledObj.OnObjectSpawn();
            }

            return objToSpawn;
        }

        /// <summary>
        /// Spawns an object using a reference Transform for either parenting or world placement.
        /// </summary>
        /// <param name="poolTag">Tag identifying the target pool.</param>
        /// <param name="referenceTransform">Transform used as parent or world-space spawn reference.</param>
        /// <param name="setAsParent">If true, parents the object to referenceTransform at local origin.</param>
        /// <returns>The activated GameObject, or null if the pool does not exist or cannot expand.</returns>
        public GameObject SpawnFromPool(string poolTag, Transform referenceTransform, bool setAsParent = false)
        {
            if (referenceTransform == null)
            {
                return SpawnFromPool(poolTag, Vector3.zero, Quaternion.identity);
            }

            return setAsParent
                ? SpawnFromPool(poolTag, Vector3.zero, Quaternion.identity, referenceTransform)
                : SpawnFromPool(poolTag, referenceTransform.position, referenceTransform.rotation);
        }

        /// <summary>
        /// Returns an active object to its corresponding pool, resets its Transform, and deactivates it.
        /// </summary>
        /// <param name="poolTag">Tag identifying the pool the object belongs to.</param>
        /// <param name="objToReturn">GameObject instance to return.</param>
        public void ReturnToPool(string poolTag, GameObject objToReturn)
        {
            if (objToReturn == null)
            {
                return;
            }

            if (!_poolDictionary.TryGetValue(poolTag, out Queue<GameObject> objectQueue))
            {
                Debug.LogError($"[ObjectPooler] Cannot return object. Pool with tag '{poolTag}' does not exist.");
                return;
            }

            // Prevent double-enqueueing if ReturnToPool is called more than once on the same instance.
            if (!objToReturn.activeSelf)
            {
                return;
            }

            if (objToReturn.TryGetComponent(out IPooledObject pooledObj))
            {
                pooledObj.OnObjectReturn();
            }

            objToReturn.SetActive(false);
            objToReturn.transform.SetParent(transform, false);
            objToReturn.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            objectQueue.Enqueue(objToReturn);
        }

        private GameObject CreatePooledInstance(GameObject prefab)
        {
            GameObject instance = Instantiate(prefab, transform);
            instance.SetActive(false);
            return instance;
        }
    }
}