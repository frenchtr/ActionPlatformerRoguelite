using System.Collections.Generic;
using UnityEngine;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.PlayerCharacter
{
    public sealed class CharacterStateMachine
    {
        private readonly List<ICharacterCapability> capabilities = new();

        private CharacterState root;

        private bool started;

        public CharacterState Root => this.root;

        public CharacterState ActiveLeaf { get; private set; }

        public LocomotionState Locomotion { get; private set; }

        public void SetRoot(CharacterState rootState)
        {
            this.root = rootState;
            this.Locomotion = rootState as LocomotionState;
        }

        public void SetLocomotion(LocomotionState locomotion)
        {
            this.Locomotion = locomotion;
            this.root = locomotion;
        }

        public void AddCapability(ICharacterCapability capability)
        {
            if (capability == null || this.capabilities.Contains(capability))
            {
                return;
            }

            this.capabilities.Add(capability);
        }

        public void Start(CharacterSimulationContext context)
        {
            if (this.root == null || this.started)
            {
                return;
            }

            this.started = true;
            if (this.Locomotion != null)
            {
                this.TransitionTo(this.Locomotion.SelectInitialLeaf(context), context);
                return;
            }

            this.root.Enter(context);
            this.ActiveLeaf = FindLeaf(this.root);
        }

        public void TransitionTo(CharacterState target, CharacterSimulationContext context)
        {
            if (target == null || this.root == null)
            {
                return;
            }

            var current = this.ActiveLeaf;
            if (ReferenceEquals(current, target))
            {
                return;
            }

            var currentPath = BuildPath(current);
            var targetPath = BuildPath(target);
            var common = FindCommonAncestorIndex(currentPath, targetPath);

            for (var i = currentPath.Count - 1; i > common; i--)
            {
                currentPath[i].Exit(context);
                if (currentPath[i].ParentState is CompositeCharacterState parent)
                {
                    parent.ClearActiveChild();
                }
            }

            for (var i = common + 1; i < targetPath.Count; i++)
            {
                var state = targetPath[i];
                if (state.ParentState is CompositeCharacterState parent)
                {
                    parent.EnterChild(state, context);
                }
                else
                {
                    state.Enter(context);
                }
            }

            this.ActiveLeaf = target is CompositeCharacterState
                ? FindLeaf(target)
                : target;
            this.started = true;
        }

        public void Tick(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (this.root == null)
            {
                return;
            }

            if (!this.started)
            {
                this.Start(context);
            }

            for (var i = 0; i < this.capabilities.Count; i++)
            {
                this.capabilities[i].Tick(context, ref velocity);
            }

            this.ActiveLeaf?.Update(context, ref velocity);
            this.EvaluateTransitions(context, ref velocity);

            if (this.ShouldApplyGravity())
            {
                context.ApplyGravity = true;
            }
        }

        public bool IsUnder(CharacterState ancestor)
        {
            for (var state = this.ActiveLeaf; state != null; state = state.ParentState)
            {
                if (ReferenceEquals(state, ancestor))
                {
                    return true;
                }
            }

            return false;
        }

        public bool IsIn<T>() where T : CharacterState
        {
            for (var state = this.ActiveLeaf; state != null; state = state.ParentState)
            {
                if (state is T)
                {
                    return true;
                }
            }

            return false;
        }

        private bool ShouldApplyGravity()
        {
            return this.Locomotion != null
                && this.IsUnder(this.Locomotion.Airborne)
                && !this.IsIn<DashState>();
        }

        private void EvaluateTransitions(CharacterSimulationContext context, ref Vector3 velocity)
        {
            if (this.Locomotion != null)
            {
                this.Locomotion.EvaluateTransitions(context, ref velocity);
                this.ActiveLeaf = FindLeaf(this.root);
                return;
            }

            for (var state = this.ActiveLeaf; state != null; state = state.ParentState)
            {
                if (state is CompositeCharacterState composite)
                {
                    composite.EvaluateTransitions(context, ref velocity);
                }
            }

            this.ActiveLeaf = FindLeaf(this.root);
        }

        private static CharacterState FindLeaf(CharacterState state)
        {
            while (state is CompositeCharacterState composite && composite.ActiveChild != null)
            {
                state = composite.ActiveChild;
            }

            return state;
        }

        private static List<CharacterState> BuildPath(CharacterState state)
        {
            var path = new List<CharacterState>();
            for (var current = state; current != null; current = current.ParentState)
            {
                path.Add(current);
            }

            path.Reverse();
            return path;
        }

        private static int FindCommonAncestorIndex(List<CharacterState> a, List<CharacterState> b)
        {
            var max = Mathf.Min(a.Count, b.Count) - 1;
            var common = -1;
            for (var i = 0; i <= max; i++)
            {
                if (!ReferenceEquals(a[i], b[i]))
                {
                    break;
                }

                common = i;
            }

            return common;
        }
    }
}
