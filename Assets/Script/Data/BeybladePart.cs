// BeybladePart.cs
// ScriptableObject defining a single Beyblade part (Main Body, Ratchet, or Bit)

using UnityEngine;

namespace BeybladeShop
{
    [CreateAssetMenu(fileName = "NewBeybladePart", menuName = "BeybladeShop/Beyblade Part")]
    public class BeybladePart : ScriptableObject
    {
        [Header("Identity")]
        public string partName;
        public string partID;
        public PartCategory category;

        [Header("Base Stats")]
        public int hpAmount;

        // ---- Main Body specific ----
        [Header("Main Body Stats (if applicable)")]
        public int attackValue;
        public int defenceValue;
        public SpecialAbility specialAbility = SpecialAbility.None;
        public SpinDirection spinDirection = SpinDirection.Right;

        // ---- Ratchet specific ----
        [Header("Ratchet Stats (if applicable)")]
        public int durabilityValue;
        public int ratchetDefenceBonus;
        public int ratchetAttackBonus;
        public int ratchetSpeedBonus;

        // ---- Bit specific ----
        [Header("Bit Stats (if applicable)")]
        public int moveSpeedValue;

        [Header("Visuals")]
        public Sprite partIcon;
        public GameObject partPrefab;

        [Header("Rarity")]
        [Range(0f, 1f)]
        public float dropWeight = 1f; // Relative weight for pack opening
    }
}
