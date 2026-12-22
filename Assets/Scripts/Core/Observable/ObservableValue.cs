using System;
using System.Collections.Generic;

namespace VampireService.Core
{
    public sealed class ObservableValue<T>
    {
        private readonly IEqualityComparer<T> comparer;
        private T current;

        public event Action<T> Changed;

        public ObservableValue(T initial = default, IEqualityComparer<T> comparer = null)
        {
            current = initial;
            this.comparer = comparer ?? EqualityComparer<T>.Default;
        }

        public T Value
        {
            get => current;
            set
            {
                if (comparer.Equals(current, value))
                {
                    return;
                }

                current = value;
                Changed?.Invoke(current);
            }
        }

        public void SetSilently(T value)
        {
            current = value;
        }

        // For when T is a mutable reference type that changed internally.
        public void ForceNotify()
        {
            Changed?.Invoke(current);
        }

        public IDisposable Subscribe(Action<T> listener, bool invokeNow = true)
        {
            if (listener == null)
            {
                throw new ArgumentNullException(nameof(listener));
            }

            Changed += listener;

            if (invokeNow)
            {
                listener(current);
            }

            return new Subscription(this, listener);
        }

        public override string ToString()
        {
            return current == null ? "null" : current.ToString();
        }

        private sealed class Subscription : IDisposable
        {
            private ObservableValue<T> owner;
            private Action<T> listener;

            public Subscription(ObservableValue<T> owner, Action<T> listener)
            {
                this.owner = owner;
                this.listener = listener;
            }

            public void Dispose()
            {
                if (owner == null)
                {
                    return;
                }

                owner.Changed -= listener;
                owner = null;
                listener = null;
            }
        }
    }
}
