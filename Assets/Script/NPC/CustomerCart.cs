// CustomerCart.cs
// Attach to your NPC Customer prefab.

using System.Collections.Generic;
using UnityEngine;

namespace BeybladeShop
{
    [System.Serializable]
    public class CartItem
    {
        public string itemName;
        public float unitPrice;
        public int quantity;
        public float LineTotal => unitPrice * quantity;
    }

    public class CustomerCart : MonoBehaviour
    {
        public List<CartItem> items = new();

        // Call this when the NPC picks up a product
        public void AddItem(string name, float price, int qty)
        {
            // If same item already in cart, stack it
            var existing = items.Find(i => i.itemName == name);
            if (existing != null)
                existing.quantity += qty;
            else
                items.Add(new CartItem { itemName = name, unitPrice = price, quantity = qty });
        }

        public float GrandTotal()
        {
            float total = 0f;
            foreach (var item in items) total += item.LineTotal;
            return total;
        }
    }
}
