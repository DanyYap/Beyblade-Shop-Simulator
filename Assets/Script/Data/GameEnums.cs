// GameEnums.cs
// All enumerations used throughout Beyblade Shop Simulator

namespace BeybladeShop
{
    public enum PartCategory
    {
        MainBody,
        Ratchet,
        Bit
    }

    public enum SpecialAbility
    {
        None,
        IncreaseSpeedOnLaunch,     // Increase Speed 5 seconds from start launch
        IncreaseDefenceOverTime,   // Increase 1 value defence per second after launch
        IncreaseDurabilityLate     // Increase Durability after 7 seconds launch
    }

    public enum SpinDirection
    {
        Right,
        Left
    }

    public enum ItemCategory
    {
        Beyblade,
        Stadium,
        Launcher
    }

    public enum PackTier
    {
        BX,   // Beginner
        RX,   // Rookie
        CX,   // Champion
        UX    // Ultimate
    }

    public enum ShopLevel
    {
        Beginner    = 1,
        HobbyShop   = 2,
        Specialist  = 3,
        Tournament  = 4,
        Elite       = 5
    }

    public enum TournamentTier
    {
        Local,
        Regional,
        National,
        World
    }

    public enum SynergyType
    {
        None,
        AttackCombo,    // +10% Attack
        DefenseCombo,   // +15% Defense
        SpeedCombo,     // +10% Move Speed
        LegendaryCombo  // Unique passive ability
    }

    public enum BattleEndReason
    {
        HPDepleted,
        ExitedStadium,
        TimeLimit
    }

    public enum RackSize
    {
        Small,   // $20 - 3 slots
        Normal,  // $40 - 6 slots
        Big,     // $60 - 9 slots
        Huge     // $80 - 12 slots
    }
}
