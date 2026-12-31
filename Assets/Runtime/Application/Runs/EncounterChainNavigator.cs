using System;
using TravisRFrench.ActionPlatformerRoguelite.Domain.Rooms;
using TravisRFrench.ActionPlatformerRoguelite.Content.Runs;

using TravisRFrench.ActionPlatformerRoguelite.Domain.Runs;
namespace TravisRFrench.ActionPlatformerRoguelite.Application.Runs
{
    /// <summary>
    /// Pure encounter-chain progression state: index, wire target, walkout/re-anchor flags.
    /// Scene I/O lives on <see cref="EncounterWindowCoordinator"/>; seam wiring on
    /// <see cref="ChainSeamCoordinator"/>; orchestration on <see cref="RunDriver"/>.
    /// </summary>
    public sealed class EncounterChainNavigator
    {
        private RunSequence chain;
        private int currentChainIndex;
        private int wiredAdvanceTargetIndex = -1;
        private bool bossEncounterReached;
        private bool pendingPostVictoryReanchor;

        public RunSequence Chain => this.chain;

        public int CurrentChainIndex => this.currentChainIndex;

        public int WiredAdvanceTargetIndex => this.wiredAdvanceTargetIndex;

        public bool BossEncounterReached => this.bossEncounterReached;

        public bool PendingPostVictoryReanchor => this.pendingPostVictoryReanchor;

        public void Bind(RunSequence encounterChain)
        {
            this.chain = encounterChain ?? throw new ArgumentNullException(nameof(encounterChain));
            this.currentChainIndex = this.chain.StartHomeIndex;
            this.wiredAdvanceTargetIndex = -1;
            this.bossEncounterReached = false;
            this.pendingPostVictoryReanchor = false;
        }

        public void ClearChain()
        {
            this.chain = null;
            this.currentChainIndex = 0;
            this.wiredAdvanceTargetIndex = -1;
            this.bossEncounterReached = false;
            this.pendingPostVictoryReanchor = false;
        }

        public void ResetForDeathRecovery()
        {
            this.currentChainIndex = 0;
            this.wiredAdvanceTargetIndex = -1;
            this.bossEncounterReached = false;
            this.pendingPostVictoryReanchor = false;
            this.chain = null;
        }

        public RunSequence Reanchor(EncounterChainDefinition definition)
        {
            this.chain = new RunSequence(definition);
            this.currentChainIndex = this.chain.StartHomeIndex;
            this.wiredAdvanceTargetIndex = -1;
            this.bossEncounterReached = false;
            this.pendingPostVictoryReanchor = false;
            return this.chain;
        }

        public void OnRunEndedVictory()
        {
            this.pendingPostVictoryReanchor = true;
        }

        public void ClearPendingReanchor()
        {
            this.pendingPostVictoryReanchor = false;
        }

        public void ClearBossEncounterReached()
        {
            this.bossEncounterReached = false;
        }

        public int ComputeWireTargetIndex()
        {
            if (this.chain == null)
            {
                return -1;
            }

            var targetIndex = this.currentChainIndex + 1;
            return targetIndex >= this.chain.Count ? -1 : targetIndex;
        }

        public void SetWireTarget(int index)
        {
            this.wiredAdvanceTargetIndex = index;
        }

        public void ClearWireTarget()
        {
            this.wiredAdvanceTargetIndex = -1;
        }

        public bool TryValidateAdvance(int newIndex, bool runActive, bool trackerHasEnded)
        {
            if (this.chain == null)
            {
                return false;
            }

            if (newIndex <= this.currentChainIndex || newIndex >= this.chain.Count)
            {
                return false;
            }

            return runActive || this.CanAdvanceDuringWalkout(newIndex, trackerHasEnded);
        }

        public void CommitAdvance(int newIndex)
        {
            if (this.chain == null)
            {
                return;
            }

            this.currentChainIndex = newIndex;
            if (this.chain.GetRoomType(newIndex) == RoomType.Boss)
            {
                this.bossEncounterReached = true;
            }
        }

        public bool IsHubExitGateTarget()
        {
            if (this.chain == null || this.wiredAdvanceTargetIndex < 0)
            {
                return false;
            }

            if (this.chain.GetRoomType(this.currentChainIndex) != RoomType.Home)
            {
                return false;
            }

            return this.chain.GetRoomType(this.wiredAdvanceTargetIndex) == RoomType.Gate;
        }

        public bool CanAdvanceDuringWalkout(int newIndex, bool trackerHasEnded)
        {
            if (!trackerHasEnded || !this.bossEncounterReached || this.chain == null)
            {
                return false;
            }

            return newIndex > this.currentChainIndex && newIndex <= this.chain.TrailingHomeIndex;
        }

        public bool IsTrailingHubCatchUpEligible()
        {
            if (!this.pendingPostVictoryReanchor || this.chain == null)
            {
                return false;
            }

            var trailingHub = this.chain.TrailingHomeIndex;
            return this.currentChainIndex >= trailingHub - 1;
        }

        public bool IsTrailingHubWireTarget()
        {
            return this.chain != null && this.wiredAdvanceTargetIndex == this.chain.TrailingHomeIndex;
        }

        public bool ShouldPreloadBossWalkout(bool runActive)
        {
            if (this.chain == null || !this.bossEncounterReached)
            {
                return false;
            }

            // After boss clear, keep trailing hub available even when runActive is false.
            return this.currentChainIndex < this.chain.TrailingHomeIndex;
        }
    }
}
