// BattleSimulator.cs
// Turn-based battle engine for Beyblade vs Beyblade combat.
// Tick rate: 0.5 seconds | Time Limit: 60 seconds | Best of 3

using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    [Serializable]
    public class BattleBeybladeState
    {
        public BeybladeAssembly assembly;
        public int currentHP;
        public float currentDefence;
        public float currentSpeed;
        public float currentAttack;
        public int damageDealt;
        public int hitsLanded;
        public bool isAlive = true;
        public bool inStadium = true;

        // Runtime special-ability tracking
        private float _timeInBattle;
        private bool _durabilityBoosted;

        public void Initialize()
        {
            currentHP      = assembly.FinalHP;
            currentDefence = assembly.FinalDefence;
            currentSpeed   = assembly.FinalSpeed;
            currentAttack  = assembly.FinalAttack;
            damageDealt    = 0;
            hitsLanded     = 0;
            isAlive        = true;
            inStadium      = true;
            _timeInBattle  = 0f;
            _durabilityBoosted = false;
        }

        /// <summary>Updates passive special abilities each tick.</summary>
        public void TickAbilities(float tickSeconds)
        {
            _timeInBattle += tickSeconds;
            var ability = assembly.GetSpecialAbility();

            switch (ability)
            {
                case SpecialAbility.IncreaseDefenceOverTime:
                    // +1 defence per second
                    currentDefence += 1f * tickSeconds;
                    break;

                case SpecialAbility.IncreaseDurabilityLate:
                    if (_timeInBattle >= 7f && !_durabilityBoosted)
                    {
                        currentHP += Mathf.RoundToInt(assembly.FinalHP * 0.10f);
                        _durabilityBoosted = true;
                    }
                    break;
            }
        }
    }

    public class BattleRoundResult
    {
        public BeybladeAssembly winner;
        public BeybladeAssembly loser;
        public BattleEndReason endReason;
        public float battleDuration;
    }

    public class BattleMatchResult
    {
        public BeybladeAssembly matchWinner;
        public List<BattleRoundResult> rounds = new();
        public int winsA;
        public int winsB;
    }

    public class BattleSimulator : MonoBehaviour
    {
        public static BattleSimulator Instance { get; private set; }

        [Header("Battle Config")]
        [SerializeField] private float _tickRate   = 0.5f;
        [SerializeField] private float _timeLimit  = 60f;
        [SerializeField] private float _baseCritChance  = 0.05f;
        [SerializeField] private float _critMultiplier  = 1.5f;
        [SerializeField] private float _knockbackBase   = 0.1f;

        public event Action<BattleRoundResult>  OnRoundEnd;
        public event Action<BattleMatchResult>  OnMatchEnd;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // ─── Public API ───────────────────────────────────────────────────────────

        /// <summary>
        /// Starts a Best-of-3 match between two assembled Beyblades.
        /// Player must have at least 3 Beyblades; caller passes the 2 to fight.
        /// </summary>
        public void StartMatch(BeybladeAssembly bladeA, BeybladeAssembly bladeB)
        {
            StartCoroutine(RunMatch(bladeA, bladeB));
        }

        // ─── Match Loop ───────────────────────────────────────────────────────────

        private IEnumerator RunMatch(BeybladeAssembly bladeA, BeybladeAssembly bladeB)
        {
            var result = new BattleMatchResult();
            int winsA = 0, winsB = 0;

            // Best of 3
            while (winsA < 2 && winsB < 2)
            {
                yield return StartCoroutine(RunRound(bladeA, bladeB, roundResult =>
                {
                    result.rounds.Add(roundResult);
                    if (roundResult.winner == bladeA) winsA++;
                    else                               winsB++;
                    OnRoundEnd?.Invoke(roundResult);
                }));
                yield return new WaitForSeconds(1.5f); // Pause between rounds
            }

            result.matchWinner = (winsA >= 2) ? bladeA : bladeB;
            result.winsA = winsA;
            result.winsB = winsB;

            Debug.Log($"[Battle] Match over! Winner: {result.matchWinner.customName} ({winsA}-{winsB})");
            OnMatchEnd?.Invoke(result);
        }

        // ─── Single Round ─────────────────────────────────────────────────────────

        private IEnumerator RunRound(BeybladeAssembly bladeA, BeybladeAssembly bladeB,
                                     Action<BattleRoundResult> callback)
        {
            var stateA = new BattleBeybladeState { assembly = bladeA };
            var stateB = new BattleBeybladeState { assembly = bladeB };
            stateA.Initialize();
            stateB.Initialize();

            // Apply launch speed bonus from SpecialAbility.IncreaseSpeedOnLaunch (first 5 ticks)
            bool speedBoostA = bladeA.GetSpecialAbility() == SpecialAbility.IncreaseSpeedOnLaunch;
            bool speedBoostB = bladeB.GetSpecialAbility() == SpecialAbility.IncreaseSpeedOnLaunch;
            int boostTicksA = speedBoostA ? 10 : 0; // 10 ticks × 0.5s = 5 seconds
            int boostTicksB = speedBoostB ? 10 : 0;
            int ticksElapsed = 0;

            float roundTime = 0f;

            while (roundTime < _timeLimit)
            {
                yield return new WaitForSeconds(_tickRate);
                roundTime  += _tickRate;
                ticksElapsed++;

                // Apply passive abilities
                stateA.TickAbilities(_tickRate);
                stateB.TickAbilities(_tickRate);

                // Speed boost window
                float speedMultA = (boostTicksA > 0 && ticksElapsed <= boostTicksA) ? 1.25f : 1f;
                float speedMultB = (boostTicksB > 0 && ticksElapsed <= boostTicksB) ? 1.25f : 1f;

                // Simulate hit
                SimulateHit(stateA, stateB, speedMultA);
                if (!stateB.isAlive || !stateB.inStadium) break;

                SimulateHit(stateB, stateA, speedMultB);
                if (!stateA.isAlive || !stateA.inStadium) break;
            }

            // Determine round winner
            var roundResult = DetermineRoundWinner(stateA, stateB, roundTime);
            callback(roundResult);
        }

        // ─── Hit Resolution ───────────────────────────────────────────────────────

        private void SimulateHit(BattleBeybladeState attacker, BattleBeybladeState defender,
                                  float speedMult)
        {
            // Damage = max(1, attack - defence)
            float rawDamage = Mathf.Max(1f, attacker.currentAttack - defender.currentDefence);

            // Critical hit
            bool isCrit = UnityEngine.Random.value < _baseCritChance;
            if (isCrit) rawDamage *= _critMultiplier;

            int damage = Mathf.RoundToInt(rawDamage);
            defender.currentHP -= damage;
            attacker.damageDealt += damage;
            attacker.hitsLanded++;

            // Knockback / exit chance
            float attackDiff = Mathf.Max(0f, attacker.currentAttack - defender.currentDefence);
            float knockbackChance = _knockbackBase + (attackDiff + attacker.currentSpeed * speedMult) * 0.01f;
            if (UnityEngine.Random.value < knockbackChance)
            {
                defender.inStadium = false;
                Debug.Log($"[Battle] {defender.assembly.customName} knocked out of stadium!");
            }

            if (defender.currentHP <= 0)
            {
                defender.currentHP = 0;
                defender.isAlive   = false;
            }
        }

        // ─── Winner Resolution ────────────────────────────────────────────────────

        private BattleRoundResult DetermineRoundWinner(BattleBeybladeState stateA,
                                                        BattleBeybladeState stateB,
                                                        float roundTime)
        {
            var result = new BattleRoundResult { battleDuration = roundTime };

            bool aOut = !stateA.isAlive || !stateA.inStadium;
            bool bOut = !stateB.isAlive || !stateB.inStadium;

            if (bOut && !aOut)
            {
                result.winner    = stateA.assembly;
                result.loser     = stateB.assembly;
                result.endReason = !stateB.isAlive ? BattleEndReason.HPDepleted : BattleEndReason.ExitedStadium;
            }
            else if (aOut && !bOut)
            {
                result.winner    = stateB.assembly;
                result.loser     = stateA.assembly;
                result.endReason = !stateA.isAlive ? BattleEndReason.HPDepleted : BattleEndReason.ExitedStadium;
            }
            else
            {
                // Time limit or simultaneous - determine by HP → Damage Dealt → Hits
                result.endReason = BattleEndReason.TimeLimit;
                if (stateA.currentHP != stateB.currentHP)
                    (result.winner, result.loser) = stateA.currentHP > stateB.currentHP
                        ? (stateA.assembly, stateB.assembly)
                        : (stateB.assembly, stateA.assembly);
                else if (stateA.damageDealt != stateB.damageDealt)
                    (result.winner, result.loser) = stateA.damageDealt > stateB.damageDealt
                        ? (stateA.assembly, stateB.assembly)
                        : (stateB.assembly, stateA.assembly);
                else
                    (result.winner, result.loser) = stateA.hitsLanded >= stateB.hitsLanded
                        ? (stateA.assembly, stateB.assembly)
                        : (stateB.assembly, stateA.assembly);
            }

            Debug.Log($"[Battle] Round ended: {result.winner.customName} wins by {result.endReason}");
            return result;
        }
    }
}
