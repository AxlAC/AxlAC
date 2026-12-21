namespace Core.ObjectPooling
{
    /// <summary>
    /// Implement this interface on pooled components that need to reset or initialize state
    /// when spawned from or returned to an <see cref="ObjectPooler"/>.
    /// </summary>
    public interface IPooledObject
    {
        /// <summary>
        /// Called immediately after the object is retrieved and activated from the pool.
        /// </summary>
        void OnObjectSpawn();

        /// <summary>
        /// Called right before the object is deactivated and returned to the pool.
        /// </summary>
        void OnObjectReturn();
    }
}