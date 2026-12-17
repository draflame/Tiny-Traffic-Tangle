namespace TTT.Pooling
{
    public interface IPoolable
    {
        // Explicit callbacks run while the object is inactive. Do not return from OnDisable.
        void OnPoolRent();
        void OnPoolReturn();
    }
}
