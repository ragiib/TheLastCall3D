using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCall.Interaction
{
    public class Inventory : MonoBehaviour
    {
        public static Inventory Active { get; private set; }

        public event Action OnChanged;

        public IReadOnlyList<ItemData> Items => _items;

        private readonly List<ItemData> _items = new List<ItemData>();

        private void Awake()
        {
            Active = this;
        }

        private void OnDestroy()
        {
            if (Active == this)
            {
                Active = null;
            }
        }

        public bool Add(ItemData item)
        {
            if (item == null || _items.Contains(item))
            {
                return false;
            }

            _items.Add(item);
            OnChanged?.Invoke();
            return true;
        }

        public bool Has(ItemData item)
        {
            return item != null && _items.Contains(item);
        }

        public bool Remove(ItemData item)
        {
            if (item == null || !_items.Remove(item))
            {
                return false;
            }

            OnChanged?.Invoke();
            return true;
        }
    }
}
