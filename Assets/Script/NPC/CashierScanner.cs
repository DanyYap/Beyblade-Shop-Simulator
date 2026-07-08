using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    public class CashierScanner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private CashierMonitorUI _monitor;
        [SerializeField] private Transform _counterPoint;
        [SerializeField] private Transform _queuePointsRoot;

        [Header("Checkout")]
        [SerializeField] private KeyCode _completeCheckoutKey = KeyCode.F;
        [SerializeField] private bool _allowKeyboardCompletion = true;
        [SerializeField] private float _scanDelaySeconds = 0.2f;

        private readonly List<NPCStateController> _queue = new();
        private NPCStateController _activeCustomer;
        private CustomerCart _activeCart;
        private Coroutine _receiptRoutine;

        public bool HasActiveCustomer => _activeCustomer != null;

        private void Awake()
        {
            if (_counterPoint == null)
            {
                GameObject counterPoint = GameObject.Find("Counter Point");
                if (counterPoint != null) _counterPoint = counterPoint.transform;
            }

            if (_queuePointsRoot == null)
            {
                GameObject queuePoint = GameObject.Find("Queue Point");
                if (queuePoint != null) _queuePointsRoot = queuePoint.transform;
            }
        }

        private void Update()
        {
            RemoveMissingCustomers();

            if (_allowKeyboardCompletion && _activeCustomer != null &&
                Input.GetKeyDown(_completeCheckoutKey))
            {
                CompleteCurrentCheckout();
            }
        }

        public bool TryJoinQueue(NPCStateController customer)
        {
            if (customer == null)
            {
                return false;
            }

            RemoveMissingCustomers();
            if (_queue.Contains(customer))
            {
                return true;
            }

            _queue.Add(customer);
            return true;
        }

        public bool IsFirstInQueue(NPCStateController customer)
        {
            RemoveMissingCustomers();
            return _queue.Count > 0 && _queue[0] == customer;
        }

        public Vector3 GetQueueDestination(NPCStateController customer)
        {
            RemoveMissingCustomers();
            int index = _queue.IndexOf(customer);

            if (index <= 0)
            {
                return _counterPoint != null ? _counterPoint.position : transform.position;
            }

            int queueSlotIndex = index - 1;
            if (_queuePointsRoot != null && queueSlotIndex < _queuePointsRoot.childCount)
            {
                return _queuePointsRoot.GetChild(queueSlotIndex).position;
            }

            Vector3 start = _queuePointsRoot != null
                ? _queuePointsRoot.position
                : (_counterPoint != null ? _counterPoint.position : transform.position);
            Vector3 direction = _queuePointsRoot != null ? _queuePointsRoot.forward : -transform.forward;
            return start + direction * queueSlotIndex;
        }

        public bool TryBeginCheckout(NPCStateController customer, CustomerCart cart)
        {
            if (customer == null || cart == null || cart.items.Count == 0 ||
                !IsFirstInQueue(customer))
            {
                return false;
            }

            if (_activeCustomer != null)
            {
                return _activeCustomer == customer;
            }

            _activeCustomer = customer;
            _activeCart = cart;

            if (_receiptRoutine != null)
            {
                StopCoroutine(_receiptRoutine);
            }

            _receiptRoutine = StartCoroutine(DisplayReceipt(customer, cart));
            Debug.Log($"[Cashier] {customer.name} is waiting for the player to complete checkout.");
            return true;
        }

        // Bind a UI Done button to this method, or press F while a customer is active.
        public void CompleteCurrentCheckout()
        {
            if (_activeCustomer == null || _activeCart == null)
            {
                Debug.Log("[Cashier] There is no customer ready to check out.");
                return;
            }

            NPCStateController completedCustomer = _activeCustomer;
            float total = _activeCart.GrandTotal();

            if (_receiptRoutine != null)
            {
                StopCoroutine(_receiptRoutine);
                _receiptRoutine = null;
            }

            _queue.Remove(completedCustomer);
            _activeCustomer = null;
            _activeCart = null;
            _monitor?.ClearReceipt();
            PlayerInventory.Instance?.AddMoney(total);

            Debug.Log($"[Cashier] Checkout completed. Received ${total:F2}.");
            completedCustomer.CompleteCheckout();
        }

        public void LeaveQueue(NPCStateController customer)
        {
            if (customer == null)
            {
                return;
            }

            _queue.Remove(customer);
            if (_activeCustomer != customer)
            {
                return;
            }

            if (_receiptRoutine != null)
            {
                StopCoroutine(_receiptRoutine);
                _receiptRoutine = null;
            }

            _activeCustomer = null;
            _activeCart = null;
            _monitor?.ClearReceipt();
        }

        private IEnumerator DisplayReceipt(NPCStateController customer, CustomerCart cart)
        {
            _monitor?.ClearReceipt();

            foreach (CartItem item in cart.items)
            {
                if (_activeCustomer != customer)
                {
                    yield break;
                }

                _monitor?.AddReceiptRow(item.itemName, item.unitPrice, item.quantity);
                yield return new WaitForSeconds(_scanDelaySeconds);
            }

            if (_activeCustomer == customer)
            {
                _monitor?.ShowGrandTotal(cart.GrandTotal());
            }

            _receiptRoutine = null;
        }

        private void RemoveMissingCustomers()
        {
            _queue.RemoveAll(customer => customer == null);
        }
    }
}
