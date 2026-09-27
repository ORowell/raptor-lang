using System.Runtime.InteropServices;

namespace Raptor.Compilation.Meta
{
    public class MetaAllocator
    {
        private const int ArenaSize = 1_000_000; // 1 MB

        private readonly List<IntPtr> _allocs;
        private int _currentArenaPosition = 0;

        public MetaAllocator()
        {
            _allocs = new List<IntPtr>();
            AddNewArena();
        }

        public unsafe T* Alloc<T>(int count = 1) where T: unmanaged
        {
            int size = sizeof(T) * count;

            int newPosition = _currentArenaPosition + size;
            if(newPosition > ArenaSize)
            {
                AddNewArena();
                newPosition = size;
            }

            _currentArenaPosition = newPosition;
            return (T*)(_allocs[_allocs.Count - 1] + _currentArenaPosition - size);
        }

        private void AddNewArena()
        {
            _allocs.Add(Marshal.AllocHGlobal(ArenaSize));
            _currentArenaPosition = 0;
        }
    }
}
