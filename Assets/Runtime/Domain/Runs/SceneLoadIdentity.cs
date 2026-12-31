namespace TravisRFrench.ActionPlatformerRoguelite.Domain.Runs
{
    /// <summary>
    /// Decides which loaded scene instance belongs to a load that just finished.
    /// Matching "anything appended past the old scene count" picks the wrong instance
    /// once an earlier scene unloads while the load is in flight: the new scene shifts
    /// down, the discard misses it, and the next run inherits that module's locked doors.
    /// </summary>
    public static class SceneLoadIdentity
    {
        public static bool BelongsToThisLoad(
            ulong handle,
            string sceneName,
            bool isLoaded,
            string expectedName,
            ulong[] handlesBefore)
        {
            if (!isLoaded || string.IsNullOrEmpty(expectedName) || sceneName != expectedName)
            {
                return false;
            }

            if (handlesBefore == null)
            {
                return true;
            }

            for (var i = 0; i < handlesBefore.Length; i++)
            {
                if (handlesBefore[i] == handle)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
