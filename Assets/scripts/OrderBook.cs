using System;
using UnityEngine;

namespace HrustVectorDemo
{
    [Serializable]
    public class Order
    {
        public string customer, note, liquid;
        public bool wantsPepper, deliveryLate;
        public int saltMin, saltMax, fee;
        public bool Valid => !string.IsNullOrWhiteSpace(customer) && !string.IsNullOrWhiteSpace(note) && (liquid == "рассол" || liquid == "маринад" || liquid == "соус") && saltMin >= 0 && saltMin <= saltMax && saltMax <= 100 && fee >= 2 && fee <= 1000;
    }

    [Serializable]
    public class OrderBook
    {
        public Order[] orders;
        public static bool TryRead(TextAsset source, out OrderBook book)
        {
            book = null;
            if (source == null)
                return false;
            try
            {
                var candidate = JsonUtility.FromJson<OrderBook>(source.text);
                if (candidate == null || candidate.orders == null)
                    return false;
                if (candidate.orders.Length == 0 || candidate.orders.Length > 100)
                    return false;
                foreach (var order in candidate.orders)
                {
                    if (order == null || !order.Valid)
                        return false;
                }

                book = candidate;
                return true;
            }
            catch (ArgumentException)
            {
                return false;
            }
        }
    }
}
