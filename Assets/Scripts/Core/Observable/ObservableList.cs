using System;
using System.Collections;
using System.Collections.Generic;

namespace VampireService.Core
{
    /// <summary>
    /// A list that notifies listeners when items are added, removed, or replaced
    /// wholesale. Read access goes through IReadOnlyList so views cannot mutate it.
    /// </summary>
    public sealed class ObservableList<T> : IReadOnlyList<T>
    {
        private readonly List<T> items;

        /// <summary>Raised after an item is inserted, with its index.</summary>
        public event Action<int, T> ItemAdded;

        /// <summary>Raised after an item is removed, with the index it had.</summary>
        public event Action<int, T> ItemRemoved;

        /// <summary>Raised after Clear or ReplaceAll. Listeners should redraw everything.</summary>
        public event Action Reset;

        public ObservableList()
        {
            items = new List<T>();
        }

        public ObservableList(IEnumerable<T> items)
        {
            this.items = new List<T>(items);
        }

        public int Count => items.Count;

        public T this[int index] => items[index];

        public void Add(T item)
        {
            items.Add(item);
            ItemAdded?.Invoke(items.Count - 1, item);
        }

        public void Insert(int index, T item)
        {
            items.Insert(index, item);
            ItemAdded?.Invoke(index, item);
        }

        public bool Remove(T item)
        {
            int index = items.IndexOf(item);
            if (index < 0)
            {
                return false;
            }

            RemoveAt(index);
            return true;
        }

        public void RemoveAt(int index)
        {
            T item = items[index];
            items.RemoveAt(index);
            ItemRemoved?.Invoke(index, item);
        }

        public void Clear()
        {
            if (items.Count == 0)
            {
                return;
            }

            items.Clear();
            Reset?.Invoke();
        }

        /// <summary>
        /// Replaces every item and raises Reset once. The map uses this each
        /// morning when NPCs respawn.
        /// </summary>
        public void ReplaceAll(IEnumerable<T> nItems)
        {
            // Copy first so passing this list (or a view over it) is safe.
            var snapshot = new List<T>(nItems);
            this.items.Clear();
            this.items.AddRange(snapshot);
            Reset?.Invoke();
        }

        public int IndexOf(T item) => items.IndexOf(item);

        public bool Contains(T item) => items.Contains(item);

        /// <summary>
        /// Subscribes to all three events at once and returns one handle that
        /// removes them. With invokeNow, onReset is called immediately so the
        /// view can build its initial contents.
        /// </summary>
        public IDisposable Subscribe(
            Action<int, T> onAdded,
            Action<int, T> onRemoved,
            Action onReset,
            bool invokeNow = true
        )
        {
            if (onAdded != null)
                ItemAdded += onAdded;
            if (onRemoved != null)
                ItemRemoved += onRemoved;
            if (onReset != null)
                Reset += onReset;

            if (invokeNow)
            {
                onReset?.Invoke();
            }

            return new Subscription(this, onAdded, onRemoved, onReset);
        }

        // Struct enumerator: foreach over the concrete type does not allocate.
        public List<T>.Enumerator GetEnumerator() => items.GetEnumerator();

        IEnumerator<T> IEnumerable<T>.GetEnumerator() => items.GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => items.GetEnumerator();

        private sealed class Subscription : IDisposable
        {
            private ObservableList<T> owner;
            private readonly Action<int, T> onAdded;
            private readonly Action<int, T> onRemoved;
            private readonly Action onReset;

            public Subscription(
                ObservableList<T> owner,
                Action<int, T> onAdded,
                Action<int, T> onRemoved,
                Action onReset
            )
            {
                this.owner = owner;
                this.onAdded = onAdded;
                this.onRemoved = onRemoved;
                this.onReset = onReset;
            }

            public void Dispose()
            {
                if (owner == null)
                {
                    return;
                }

                if (onAdded != null)
                    owner.ItemAdded -= onAdded;
                if (onRemoved != null)
                    owner.ItemRemoved -= onRemoved;
                if (onReset != null)
                    owner.Reset -= onReset;
                owner = null;
            }
        }
    }
}
