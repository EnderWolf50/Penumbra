using Newtonsoft.Json;
using Newtonsoft.Json.Converters;

namespace Penumbra.Meta.Manipulations;

[JsonConverter(typeof(StringEnumConverter))]
public enum GlobalEqpType
{
    DoNotHideEarrings,
    DoNotHideNecklace,
    DoNotHideBracelets,
    DoNotHideRingR,
    DoNotHideRingL,
    DoNotHideHrothgarHats,
    DoNotHideVieraHats,
    HideHorns,
    HideVieraEars,
    HideMiqoteEars,
}

public static class GlobalEqpExtensions
{
    public static bool HasCondition(this GlobalEqpType type)
        => type switch
        {
            GlobalEqpType.DoNotHideEarrings     => true,
            GlobalEqpType.DoNotHideNecklace     => true,
            GlobalEqpType.DoNotHideBracelets    => true,
            GlobalEqpType.DoNotHideRingR        => true,
            GlobalEqpType.DoNotHideRingL        => true,
            GlobalEqpType.DoNotHideHrothgarHats => false,
            GlobalEqpType.DoNotHideVieraHats    => false,
            GlobalEqpType.HideHorns             => false,
            GlobalEqpType.HideVieraEars         => false,
            GlobalEqpType.HideMiqoteEars        => false,
            _                                   => false,
        };


    public static ReadOnlySpan<byte> ToName(this GlobalEqpType type)
        => type switch
        {
            GlobalEqpType.DoNotHideEarrings     => Loc.U8("Always Show Earrings"),
            GlobalEqpType.DoNotHideNecklace     => Loc.U8("Always Show Necklaces"),
            GlobalEqpType.DoNotHideBracelets    => Loc.U8("Always Show Bracelets"),
            GlobalEqpType.DoNotHideRingR        => Loc.U8("Always Show Rings (Right Finger)"),
            GlobalEqpType.DoNotHideRingL        => Loc.U8("Always Show Rings (Left Finger)"),
            GlobalEqpType.DoNotHideHrothgarHats => Loc.U8("Always Show Hats for Hrothgar"),
            GlobalEqpType.DoNotHideVieraHats    => Loc.U8("Always Show Hats for Viera"),
            GlobalEqpType.HideHorns             => Loc.U8("Always Hide Horns (Au Ra)"),
            GlobalEqpType.HideVieraEars         => Loc.U8("Always Hide Ears (Viera)"),
            GlobalEqpType.HideMiqoteEars        => Loc.U8("Always Hide Ears (Miqo'te)"),
            _                                   => "\0"u8,
        };

    public static ReadOnlySpan<byte> ToDescription(this GlobalEqpType type)
        => type switch
        {
            GlobalEqpType.DoNotHideEarrings => Loc.U8("Prevents the game from hiding earrings through other models when a specific earring is worn."),
            GlobalEqpType.DoNotHideNecklace =>
                Loc.U8("Prevents the game from hiding necklaces through other models when a specific necklace is worn."),
            GlobalEqpType.DoNotHideBracelets =>
                Loc.U8("Prevents the game from hiding bracelets through other models when a specific bracelet is worn."),
            GlobalEqpType.DoNotHideRingR =>
                Loc.U8("Prevents the game from hiding rings worn on the right finger through other models when a specific ring is worn on the right finger."),
            GlobalEqpType.DoNotHideRingL =>
                Loc.U8("Prevents the game from hiding rings worn on the left finger through other models when a specific ring is worn on the left finger."),
            GlobalEqpType.DoNotHideHrothgarHats =>
                Loc.U8("Prevents the game from hiding any hats for Hrothgar that are normally flagged to not display on them."),
            GlobalEqpType.DoNotHideVieraHats =>
                Loc.U8("Prevents the game from hiding any hats for Viera that are normally flagged to not display on them."),
            GlobalEqpType.HideHorns      => Loc.U8("Forces the game to hide Au Ra horns regardless of headwear."),
            GlobalEqpType.HideVieraEars  => Loc.U8("Forces the game to hide Viera ears regardless of headwear."),
            GlobalEqpType.HideMiqoteEars => Loc.U8("Forces the game to hide Miqo'te ears regardless of headwear."),
            _                            => "\0"u8,
        };
}
