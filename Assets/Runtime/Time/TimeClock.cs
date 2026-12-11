using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Timing
{
    /// <summary>
    /// Composes <see cref="ITimeScope"/> factors and is the only writer of
    /// <see cref="UnityEngine.Time.timeScale"/>.
    /// </summary>
    public sealed class TimeClock : IDisposable
    {
        private readonly List<TimeScope> composed = new();
        private readonly List<TimeScope> local = new();

        private TimeScaleDriver driver;
        private bool disposed;

        public float Scale { get; private set; } = 1f;

        public ITimeScope CreateScope(float scale = 1f)
        {
            this.ThrowIfDisposed();
            var scope = new TimeScope(this, composed: true);
            this.composed.Add(scope);
            scope.SetScale(scale);
            return scope;
        }

        public ITimeScope CreateLocalScope(float scale = 1f)
        {
            this.ThrowIfDisposed();
            var scope = new TimeScope(this, composed: false);
            this.local.Add(scope);
            scope.SetScale(scale);
            return scope;
        }

        /// <summary>
        /// Product of every composed scope except <paramref name="excluded"/>.
        /// An empty product is 1. A pause scale of 0 cannot be divided out of <see cref="Scale"/>.
        /// </summary>
        public float ScaleWithout(ITimeScope excluded)
        {
            return Product(excluded);
        }

        /// <summary>
        /// Installs the <see cref="TimeScaleDriver"/> while playing. Edit Mode tests apply scale
        /// immediately from <see cref="ITimeScope.SetScale"/> and do not need the driver.
        /// </summary>
        public void Start()
        {
            if (this.disposed || this.driver != null || !UnityEngine.Application.isPlaying)
            {
                return;
            }

            var root = new UnityEngine.GameObject("TimeClock");
            root.hideFlags = UnityEngine.HideFlags.HideInHierarchy;
            UnityEngine.Object.DontDestroyOnLoad(root);
            this.driver = root.AddComponent<TimeScaleDriver>();
            this.driver.Bind(this);
        }

        public void Dispose()
        {
            if (this.disposed)
            {
                return;
            }

            this.disposed = true;
            this.DestroyDriver();

            var scopes = new List<TimeScope>(this.composed.Count + this.local.Count);
            scopes.AddRange(this.local);
            scopes.AddRange(this.composed);
            for (var i = 0; i < scopes.Count; i++)
            {
                scopes[i].Dispose();
            }

            this.Scale = 1f;
            UnityEngine.Time.timeScale = 1f;
        }

        internal void NotifyChanged()
        {
            if (!this.disposed)
            {
                this.Recompute();
            }
        }

        internal void Unregister(TimeScope scope)
        {
            if (scope.IsComposed)
            {
                this.composed.Remove(scope);
                if (!this.disposed)
                {
                    this.Recompute();
                }

                return;
            }

            this.local.Remove(scope);
        }

        private void Recompute()
        {
            this.Scale = this.Product(excluded: null);
            UnityEngine.Time.timeScale = this.Scale;
        }

        private float Product(ITimeScope excluded)
        {
            var product = 1f;
            var any = false;
            for (var i = 0; i < this.composed.Count; i++)
            {
                var scope = this.composed[i];
                if (!scope.IsActive || ReferenceEquals(scope, excluded))
                {
                    continue;
                }

                product *= scope.Scale;
                any = true;
            }

            return any ? product : 1f;
        }

        private void DestroyDriver()
        {
            if (this.driver == null)
            {
                return;
            }

            var root = this.driver.gameObject;
            this.driver.Bind(null);
            this.driver = null;
            if (root == null)
            {
                return;
            }

            if (UnityEngine.Application.isPlaying)
            {
                UnityEngine.Object.Destroy(root);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private void ThrowIfDisposed()
        {
            if (this.disposed)
            {
                throw new ObjectDisposedException(nameof(TimeClock));
            }
        }
    }
}
