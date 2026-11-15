#if UNITY_EDITOR
/// <summary>
/// Legacy follow-up for an APR-20 RoomController that auto-cleared Shop/Gap.
/// Kitbash APR-20 uses thin Room + Gate progression instead: Shop never publishes
/// <c>RoomClearedSignal</c>, so gold suppress is already satisfied without a patch.
/// </summary>
public static class Apr21PatchApr20GoldSuppress
{
    public static string Run()
    {
        return "OK: RoomController/Gap removed on main; Shop beat does not publish "
             + "RoomClearedSignal, so SuppressGoldReward patch is unnecessary.";
    }
}
#endif
