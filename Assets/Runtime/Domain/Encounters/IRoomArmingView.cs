using System;

namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Encounters
{
    /// <summary>
    /// What an encounter needs from the spatial shell in order to arm.
    /// The shell itself does not implement this; hosts adapt <c>Rooms.Room</c> or tests pass a fake.
    /// </summary>
    public interface IRoomArmingView
    {
        bool InhabitantsUnlocked { get; }

        bool IsPlayerInside();

        void UnlockInhabitants();

        void SubscribeEntered(Action handler);

        void UnsubscribeEntered(Action handler);
    }
}
