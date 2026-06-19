// AssemblyWorkbench.cs
// Player-facing logic to assemble a Beyblade from collected parts.
// Attach to the workbench GameObject in the scene.

using System;
using UnityEngine;

namespace BeybladeShop
{
    public class AssemblyWorkbench : MonoBehaviour
    {
        public static AssemblyWorkbench Instance { get; private set; }

        // Work-in-progress assembly
        private BeybladeAssembly _wip = new();

        public event Action<BeybladeAssembly> OnAssemblyUpdated;
        public event Action<BeybladeAssembly> OnAssemblyCompleted;

        public BeybladeAssembly WorkInProgress => _wip;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            _wip = new BeybladeAssembly();
        }

        // ─── Part Slotting ────────────────────────────────────────────────────────

        public bool SlotPart(BeybladePart part)
        {
            if (part == null) return false;

            switch (part.category)
            {
                case PartCategory.MainBody:
                    // Unslot previous main body back to inventory
                    if (_wip.mainBody != null)
                        PlayerInventory.Instance.AddPart(_wip.mainBody);

                    if (!PlayerInventory.Instance.RemovePart(part)) return false;
                    _wip.mainBody = part;
                    _wip.spinDirection = part.spinDirection;
                    break;

                case PartCategory.Ratchet:
                    if (_wip.ratchet != null)
                        PlayerInventory.Instance.AddPart(_wip.ratchet);

                    if (!PlayerInventory.Instance.RemovePart(part)) return false;
                    _wip.ratchet = part;
                    break;

                case PartCategory.Bit:
                    if (_wip.bit != null)
                        PlayerInventory.Instance.AddPart(_wip.bit);

                    if (!PlayerInventory.Instance.RemovePart(part)) return false;
                    _wip.bit = part;
                    break;

                default:
                    return false;
            }

            OnAssemblyUpdated?.Invoke(_wip);
            return true;
        }

        public void UnslotPart(PartCategory category)
        {
            switch (category)
            {
                case PartCategory.MainBody:
                    if (_wip.mainBody == null) return;
                    PlayerInventory.Instance.AddPart(_wip.mainBody);
                    _wip.mainBody = null;
                    break;
                case PartCategory.Ratchet:
                    if (_wip.ratchet == null) return;
                    PlayerInventory.Instance.AddPart(_wip.ratchet);
                    _wip.ratchet = null;
                    break;
                case PartCategory.Bit:
                    if (_wip.bit == null) return;
                    PlayerInventory.Instance.AddPart(_wip.bit);
                    _wip.bit = null;
                    break;
            }
            OnAssemblyUpdated?.Invoke(_wip);
        }

        // ─── Finalise ─────────────────────────────────────────────────────────────

        public bool FinishAssembly(string customName = "My Beyblade")
        {
            if (!_wip.IsComplete)
            {
                Debug.LogWarning("[Workbench] Assembly incomplete – need Main Body, Ratchet, and Bit.");
                return false;
            }

            _wip.customName = customName;
            PlayerInventory.Instance.AddAssembledBeyblade(_wip);

            Debug.Log($"[Workbench] Assembled: {_wip}");
            OnAssemblyCompleted?.Invoke(_wip);

            // Reset workbench
            _wip = new BeybladeAssembly();
            OnAssemblyUpdated?.Invoke(_wip);
            return true;
        }

        // ─── Preview Stats ────────────────────────────────────────────────────────

        public string GetPreviewStats()
        {
            if (!_wip.IsComplete) return "Incomplete assembly";
            return _wip.ToString();
        }
    }
}
