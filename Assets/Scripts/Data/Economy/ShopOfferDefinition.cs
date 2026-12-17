using System;
using System.Collections.Generic;
using TTT.Data.Boosters;
using UnityEngine;
namespace TTT.Data.Economy
{
    [CreateAssetMenu(fileName = "ShopOffer", menuName = "TTT/Economy/Shop Offer")]
    public sealed class ShopOfferDefinition : ScriptableObject
    {
        [SerializeField] private string offerId;
        [SerializeField] private string displayName;
        [SerializeField, Min(1)] private int price = 50;
        [SerializeField] private BoosterAmount[] items = Array.Empty<BoosterAmount>();
        public string OfferId => offerId;
        public string DisplayName => displayName;
        public int Price => price;
        public IReadOnlyList<BoosterAmount> Items => Array.AsReadOnly(items ?? Array.Empty<BoosterAmount>());
    }
}
