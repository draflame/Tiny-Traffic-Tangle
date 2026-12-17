using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
namespace TTT.Data.Economy
{
    [CreateAssetMenu(fileName = "ShopCatalog", menuName = "TTT/Economy/Shop Catalog")]
    public sealed class ShopCatalog : ScriptableObject
    {
        [SerializeField] private ShopOfferDefinition[] offers = Array.Empty<ShopOfferDefinition>();
        public IReadOnlyList<ShopOfferDefinition> Offers => Array.AsReadOnly(offers ?? Array.Empty<ShopOfferDefinition>());
        public ShopOfferDefinition Find(string id)
        {
            var matches = Offers.Where(o => o != null && o.OfferId == id).ToArray();
            return matches.Length == 1 ? matches[0] : null;
        }
    }
}
