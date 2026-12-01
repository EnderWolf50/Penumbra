using Penumbra.GameData.Enums;
using Penumbra.GameData.Structs;

namespace Penumbra.UI;

// Penumbra.GameData names slots, races, genders and EQP flags in English; these give the names Penumbra draws a catalog entry.
internal static class TwGameDataNames
{
    public static string ToTwName(this EquipSlot slot)
        => slot switch
        {
            EquipSlot.Head                           => Loc.T("Head"),
            EquipSlot.Hands                          => Loc.T("Hands"),
            EquipSlot.Legs                           => Loc.T("Legs"),
            EquipSlot.Feet                           => Loc.T("Feet"),
            EquipSlot.Body                           => Loc.T("Body"),
            EquipSlot.Ears                           => Loc.T("Earrings"),
            EquipSlot.Neck                           => Loc.T("Necklace"),
            EquipSlot.RFinger                        => Loc.T("Right Ring"),
            EquipSlot.LFinger                        => Loc.T("Left Ring"),
            EquipSlot.Wrists                         => Loc.T("Bracelets"),
            EquipSlot.MainHand or EquipSlot.BothHand => Loc.T("Primary Weapon"),
            EquipSlot.OffHand                        => Loc.T("Secondary Weapon"),
            _                                        => slot.ToName(),
        };

    public static string ToTwName(this BonusItemFlag slot)
        => slot switch
        {
            BonusItemFlag.Glasses => Loc.T("Glasses"),
            _                     => slot.ToName(),
        };

    public static string ToTwName(this ModelRace race)
        => race switch
        {
            ModelRace.Midlander  => Loc.T("Midlander"),
            ModelRace.Highlander => Loc.T("Highlander"),
            ModelRace.Elezen     => Loc.T("Elezen"),
            ModelRace.Lalafell   => Loc.T("Lalafell"),
            ModelRace.Miqote     => Loc.T("Miqo'te"),
            ModelRace.Roegadyn   => Loc.T("Roegadyn"),
            ModelRace.AuRa       => Loc.T("Au Ra"),
            ModelRace.Hrothgar   => Loc.T("Hrothgar"),
            ModelRace.Viera      => Loc.T("Viera"),
            _                    => race.ToName(),
        };

    public static string ToTwName(this Gender gender)
        => gender switch
        {
            Gender.Male      => Loc.T("Male"),
            Gender.Female    => Loc.T("Female"),
            Gender.MaleNpc   => Loc.T("Male (Child)"),
            Gender.FemaleNpc => Loc.T("Female (Child)"),
            _                => gender.ToName(),
        };

    // GenderRace.ToName is "{race} - {gender}".
    public static string ToTwName(this GenderRace genderRace)
    {
        var (gender, race) = genderRace.Split();
        return $"{race.ToTwName()} - {gender.ToTwName()}";
    }

    public static string ToTwLocalName(this EqpEntry entry)
        => entry switch
        {
            EqpEntry.BodyEnabled                    => Loc.T("Enabled"),
            EqpEntry.BodyHideWaist                  => Loc.T("Hide Waist"),
            EqpEntry.BodyHideThighs                 => Loc.T("Hide Thigh Pads"),
            EqpEntry.BodyHideGlovesS                => Loc.T("Hide Small Gloves"),
            EqpEntry.BodyHideGloveCuffs             => Loc.T("Hide Glove Cuffs"),
            EqpEntry.BodyHideGlovesM                => Loc.T("Hide Medium Gloves"),
            EqpEntry.BodyHideGlovesL                => Loc.T("Hide Large Gloves"),
            EqpEntry.BodyHideGorget                 => Loc.T("Hide Gorget"),
            EqpEntry.BodyShowLeg                    => Loc.T("Show Legs"),
            EqpEntry.BodyShowHand                   => Loc.T("Show Hands"),
            EqpEntry.BodyShowHead                   => Loc.T("Show Head"),
            EqpEntry.BodyShowNecklace               => Loc.T("Show Necklace"),
            EqpEntry.BodyShowBracelet               => Loc.T("Show Bracelet"),
            EqpEntry.BodyShowTail                   => Loc.T("Show Tail"),
            EqpEntry.BodyDisableBreastPhysics       => Loc.T("Disable Breast Physics"),
            EqpEntry.BodyUsesEvpTable               => Loc.T("Uses EVP Table"),
            EqpEntry.LegsEnabled                    => Loc.T("Enabled"),
            EqpEntry.LegsHideKneePads               => Loc.T("Hide Knee Pads"),
            EqpEntry.LegsHideBootsS                 => Loc.T("Hide Small Boots"),
            EqpEntry.LegsHideBootsM                 => Loc.T("Hide Medium Boots"),
            EqpEntry._20                            => Loc.T("Unknown 20"),
            EqpEntry.LegsShowFoot                   => Loc.T("Show Foot"),
            EqpEntry.LegsShowTail                   => Loc.T("Show Tail"),
            EqpEntry._23                            => Loc.T("Unknown 23"),
            EqpEntry.HandsEnabled                   => Loc.T("Enabled"),
            EqpEntry.HandsHideElbow                 => Loc.T("Hide Elbow"),
            EqpEntry.HandsHideForearm               => Loc.T("Hide Forearm"),
            EqpEntry._27                            => Loc.T("Unknown 27"),
            EqpEntry.HandShowBracelet               => Loc.T("Show Bracelet"),
            EqpEntry.HandShowRingL                  => Loc.T("Show Left Ring"),
            EqpEntry.HandShowRingR                  => Loc.T("Show Right Ring"),
            EqpEntry._31                            => Loc.T("Unknown 31"),
            EqpEntry.FeetEnabled                    => Loc.T("Enabled"),
            EqpEntry.FeetHideKnee                   => Loc.T("Hide Knees"),
            EqpEntry.FeetHideCalf                   => Loc.T("Hide Calves"),
            EqpEntry.FeetHideAnkle                  => Loc.T("Hide Ankles"),
            EqpEntry._36                            => Loc.T("Unknown 36"),
            EqpEntry._37                            => Loc.T("Unknown 37"),
            EqpEntry._38                            => Loc.T("Unknown 38"),
            EqpEntry._39                            => Loc.T("Unknown 39"),
            EqpEntry.HeadEnabled                    => Loc.T("Enabled"),
            EqpEntry.HeadHideScalp                  => Loc.T("Hide Scalp"),
            EqpEntry.HeadHideHair                   => Loc.T("Hide Hair"),
            EqpEntry.HeadShowHairOverride           => Loc.T("Show Hair Override"),
            EqpEntry.HeadHideNeck                   => Loc.T("Hide Neck"),
            EqpEntry.HeadShowNecklace               => Loc.T("Show Necklace"),
            EqpEntry.HeadShowEarringsHyurRoe        => Loc.T("Show Earrings (Hyur, Roegadyn)"),
            EqpEntry.HeadShowEarringsLalaElezen     => Loc.T("Show Earrings (Elezen, Lalafell)"),
            EqpEntry.HeadShowEarringsMiqoHrothViera => Loc.T("Show Earrings (Miqo'te, Hrothgar, Viera)"),
            EqpEntry.HeadShowEarringsAura           => Loc.T("Show Earrings (Au Ra)"),
            EqpEntry.HeadShowEarHuman               => Loc.T("Show Ears (Human)"),
            EqpEntry.HeadShowEarMiqote              => Loc.T("Show Ears (Miqo'te)"),
            EqpEntry.HeadShowEarAuRa                => Loc.T("Show Ears (Au Ra)"),
            EqpEntry.HeadShowEarViera               => Loc.T("Show Ears (Viera)"),
            EqpEntry.HeadDisableBangsPhysics        => Loc.T("Disable Hair Physics (Bangs)"),
            EqpEntry.HeadDisableHairPhysics         => Loc.T("Disable Hair Physics (Sides, Back)"),
            EqpEntry.HeadShowHrothgarHat            => Loc.T("Show on Hrothgar"),
            EqpEntry.HeadShowVieraHat               => Loc.T("Show on Viera"),
            EqpEntry.HeadUsesEvpTable               => Loc.T("Uses EVP Table"),
            EqpEntry._59                            => Loc.T("Unknown 59"),
            EqpEntry._60                            => Loc.T("Unknown 60"),
            EqpEntry._61                            => Loc.T("Unknown 61"),
            EqpEntry._62                            => Loc.T("Unknown 62"),
            EqpEntry._63                            => Loc.T("Unknown 63"),
            _                                       => entry.ToLocalName(),
        };
}
