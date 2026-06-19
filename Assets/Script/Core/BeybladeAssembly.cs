// BeybladeAssembly.cs
// Represents a fully assembled Beyblade at runtime, computing final stats from parts.

using System;
using UnityEngine;

namespace BeybladeShop
{
    [Serializable]
    public class BeybladeAssembly
    {
        [Header("Parts")]
        public BeybladePart mainBody;
        public BeybladePart ratchet;
        public BeybladePart bit;

        [Header("Identity")]
        public string customName = "My Beyblade";
        public SpinDirection spinDirection = SpinDirection.Right;

        // ─── Computed Final Stats ───────────────────────────────────────────────

        public int FinalHP
        {
            get
            {
                int hp = 0;
                if (mainBody != null) hp += mainBody.hpAmount;
                if (ratchet  != null) hp += ratchet.hpAmount;
                if (bit      != null) hp += bit.hpAmount;
                return ApplySynergyHP(hp);
            }
        }

        public int FinalAttack
        {
            get
            {
                int atk = 0;
                if (mainBody != null) atk += mainBody.attackValue;
                if (ratchet  != null) atk += ratchet.ratchetAttackBonus;
                return ApplySynergyAttack(atk);
            }
        }

        public int FinalDefence
        {
            get
            {
                int def = 0;
                if (mainBody != null) def += mainBody.defenceValue;
                if (ratchet  != null) def += ratchet.ratchetDefenceBonus;
                return ApplySynergyDefence(def);
            }
        }

        public int FinalSpeed
        {
            get
            {
                int spd = 0;
                if (bit    != null) spd += bit.moveSpeedValue;
                if (ratchet != null) spd += ratchet.ratchetSpeedBonus;
                return ApplySynergySpeed(spd);
            }
        }

        public SynergyType ActiveSynergy => DetectSynergy();
        public bool IsComplete => mainBody != null && ratchet != null && bit != null;

        // ─── Synergy Detection ──────────────────────────────────────────────────

        private SynergyType DetectSynergy()
        {
            if (!IsComplete) return SynergyType.None;

            bool highAttack  = mainBody.attackValue >= 8  && ratchet.ratchetAttackBonus >= 3;
            bool highDefence = mainBody.defenceValue >= 8 && ratchet.ratchetDefenceBonus >= 3;
            bool highSpeed   = bit.moveSpeedValue >= 8    && ratchet.ratchetSpeedBonus >= 3;
            bool legendary   = highAttack && highDefence && highSpeed;

            if (legendary)  return SynergyType.LegendaryCombo;
            if (highAttack)  return SynergyType.AttackCombo;
            if (highDefence) return SynergyType.DefenseCombo;
            if (highSpeed)   return SynergyType.SpeedCombo;
            return SynergyType.None;
        }

        private int ApplySynergyAttack(int base_) =>
            ActiveSynergy == SynergyType.AttackCombo || ActiveSynergy == SynergyType.LegendaryCombo
                ? Mathf.RoundToInt(base_ * 1.10f) : base_;

        private int ApplySynergyDefence(int base_) =>
            ActiveSynergy == SynergyType.DefenseCombo || ActiveSynergy == SynergyType.LegendaryCombo
                ? Mathf.RoundToInt(base_ * 1.15f) : base_;

        private int ApplySynergySpeed(int base_) =>
            ActiveSynergy == SynergyType.SpeedCombo || ActiveSynergy == SynergyType.LegendaryCombo
                ? Mathf.RoundToInt(base_ * 1.10f) : base_;

        private int ApplySynergyHP(int base_) =>
            ActiveSynergy == SynergyType.LegendaryCombo
                ? Mathf.RoundToInt(base_ * 1.10f) : base_;

        // ─── Special Ability Runtime Data ──────────────────────────────────────

        /// <summary>Returns the special ability from the Main Body (if any).</summary>
        public SpecialAbility GetSpecialAbility()
        {
            return mainBody != null ? mainBody.specialAbility : SpecialAbility.None;
        }

        public override string ToString()
        {
            return $"{customName} | HP:{FinalHP} ATK:{FinalAttack} DEF:{FinalDefence} SPD:{FinalSpeed} [{ActiveSynergy}]";
        }
    }
}
