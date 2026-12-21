namespace Core.ObjectPooling
{
    /// <summary>
    /// Allows a pooled object to store its assigned pool tag so it can return itself
    /// to the <see cref="ObjectPooler"/> without hardcoding tag strings.
    /// </summary>
    public interface IPoolTaggable
    {
        /// <summary>
        /// Assigns the pool tag associated with this instance.
        /// </summary>
        /// <param name="poolTag">The unique tag of the pool this object belongs to.</param>
        void SetPoolTag(string poolTag);
    }
}