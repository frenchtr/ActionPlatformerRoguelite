using System;
using System.Collections.Generic;

namespace TravisRFrench.ActionPlatformerRoguelite.Runtime.Offerings
{
    /// <summary>
    /// Remembers a rung a fight could not fill, and an Epic the player passed twice.
    /// </summary>
    public interface IOfferingPity
    {
        bool HasOwed(OfferingEncounter encounter, OfferingSlot slot);

        void Owe(OfferingEncounter encounter, OfferingSlot slot);

        void ClearOwed(OfferingEncounter encounter, OfferingSlot slot);

        void NoteEpic(string boonId, bool taken);

        bool TryForcedEpic(out string boonId);
    }
}
