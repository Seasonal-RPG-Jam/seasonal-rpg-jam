using System;
using System.Collections.Generic;

namespace VampireService.Core
{
    /// <summary>
    /// Collects subscriptions so a view can release them all at once.
    /// Call Clear when rebinding to a new view model, Dispose in OnDestroy.
    /// </summary>
    public sealed class DisposableBag : IDisposable
    {
        private readonly List<IDisposable> items = new List<IDisposable>();

        public bool IsDisposed { get; private set; }

        public int Count => items.Count;

        /// <summary>
        /// Adds a disposable. If the bag is already disposed, the item is
        /// disposed immediately so late bindings on a destroyed view do not leak.
        /// </summary>
        public void Add(IDisposable disposable)
        {
            if (disposable == null)
            {
                return;
            }

            if (IsDisposed)
            {
                disposable.Dispose();
                return;
            }

            items.Add(disposable);
        }

        /// <summary>
        /// Disposes everything collected so far but keeps the bag usable.
        /// Items are disposed in reverse order of addition.
        /// </summary>
        public void Clear()
        {
            if (items.Count == 0)
            {
                return;
            }

            // Copy and clear first so an item's Dispose cannot modify the list
            // we are iterating.
            IDisposable[] snapshot = items.ToArray();
            items.Clear();

            for (int i = snapshot.Length - 1; i >= 0; i--)
            {
                snapshot[i].Dispose();
            }
        }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }

            IsDisposed = true;
            Clear();
        }
    }
}
